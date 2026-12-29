// RippleXA Unity Lite. Copy this file into Assets (outside Editor).
// RippleXA Share API v1. No embedded credentials or production host.
using System;
using System.Globalization;
using System.Text;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

public static class RippleXA
{
    public enum Environment { Mock, Sandbox, Production }
    public const string Version = "0.2.4";
    const string SystemChannel = "system";
    public static bool IsInitialized { get { return session != null; } }
    public static bool IsBusy { get; private set; }

    public struct Result
    {
        public string ShareId, RefCode, CardId, ConfigVersion, Status, Error;
        public bool IsMock;
    }

    sealed class Session
    {
        public string game, ripple, install, origin, locale;
        public string attributionId, attributionToken, previewKey;
        public int accountGeneration, previewGeneration;
        public Preview preview;
        public float previewUntil;
        public Environment environment;
        public string openHost, shareHost, lastLink, openEndpoint;
        public float lastTime;
        public bool first, coldChecked, uploading;
#if UNITY_ANDROID && !UNITY_EDITOR
        public PlayReader reader;
#endif
    }
    static Session session;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        Application.deepLinkActivated -= Incoming;
        AttributionReceived = null;
        session = null;
        IsBusy = false;
#if UNITY_IOS && !UNITY_EDITOR
        iosCallback = null;
#endif
    }

    // Call once on the Unity main thread. No network request.
    public static void Init(string gameId, string rippleId, Environment environment,
                            string apiOrigin = null, string locale = null)
    {
        if (!ValidField(gameId, 20) || !ValidField(rippleId, 20) || !Enum.IsDefined(typeof(Environment), environment))
            throw new ArgumentException("Invalid gameId, rippleId or environment");
        string origin = null;
        if (environment != Environment.Mock)
        {
            // Supply a trusted HTTPS origin. Never disable certificate checks.
            Uri uri;
            if (!Https(apiOrigin, out uri) || uri.AbsolutePath != "/" ||
                uri.Query.Length != 0 || uri.Fragment.Length != 0)
                throw new ArgumentException("Expected HTTPS API origin", "apiOrigin");
            origin = uri.GetLeftPart(UriPartial.Authority);
        }
        else if (!Blank(apiOrigin)) throw new ArgumentException("Mock cannot use an API origin");

        if (Blank(locale)) locale = CultureInfo.CurrentUICulture.Name;
        if (Blank(locale)) locale = "und";
        if (!ValidField(locale, 35))
            throw new ArgumentException("Expected a locale of at most 35 UTF-8 bytes", "locale");
        if (session != null)
        {
            if (session.game == gameId && session.ripple == rippleId &&
                session.environment == environment && session.origin == origin &&
                session.locale == locale) return;
            throw new InvalidOperationException("RippleXA already initialized with different settings");
        }
        string key = "RippleXA.install." + environment;
        string install = PlayerPrefs.GetString(key, "");
        bool first = Blank(install);
        if (first)
        {
            install = Id("ins_");
            PlayerPrefs.SetString(key, install);
            PlayerPrefs.Save();
        }
        session = new Session { first = first, game = gameId, ripple = rippleId, environment = environment,
                                origin = origin, install = install, locale = locale };
    }

    static bool ValidField(string v, int max)
    {
        return !Blank(v) && v.Trim() == v && Encoding.UTF8.GetByteCount(v) <= max;
    }
    static bool Blank(string s) { return string.IsNullOrWhiteSpace(s); }
    static string Id(string prefix) { return prefix + Guid.NewGuid().ToString("N"); }
    static string Now() { return DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture); }
    static bool Https(string value, out Uri uri)
    {
        return Uri.TryCreate(value, UriKind.Absolute, out uri) && uri.Scheme == "https" &&
               uri.Host.Length > 0 && uri.UserInfo.Length == 0;
    }

    // Preview cannot include install_id or receipt fields. Keep credentials out of public Result.
    [Serializable] class AppInfo
    {
        public string game_id, ripple_id, bundle_id, app_version, sdk_version, locale, platform;
    }
    [Serializable] class Context : AppInfo { public string install_id; }
    [Serializable] sealed class Query : AppInfo
    {
        public string config_id, scenario_id, channel;
    }
    [Serializable] sealed class Create : Context
    {
        public string config_id, share_id, occurred_at, scenario_id, user_key, channel = SystemChannel;
    }
    [Serializable] public sealed class Card { public string share_copy = "", title = "", desc = "", image_url = ""; }
    [Serializable] public class Preview
    {
        public string config_id = "", config_version = "", card_id = "", locale = "";
        public int cache_ttl_seconds;
        public string[] channels;
        public Card card;
    }
    [Serializable] sealed class Reply : Preview
    {
        public string share_id = "", ref_code = "";
        public string share_url = "", event_token = "", expires_at = "";

    }
    [Serializable] sealed class ShareEvent
    {
        public string event_id = Id("evt_"), occurred_at = Now(), event_name = "share_result";
        public string share_id, ref_code, result;
    }
    [Serializable] sealed class Batch : Context { public ShareEvent[] events; }
    [Serializable] sealed class Rejection
    {
        public string event_id = "", code = "";
    }
    [Serializable] sealed class Ack
    {
        public string[] accepted = null, duplicate = null;
        public Rejection[] rejected = null;
    }

    // A 200 response can contain a per-event rejection. Lite posts one event at a time.
    static string EventError(Ack ack, string id, string error)
    {
        if (!Blank(error)) return error;
        if (ack == null) return "event_rejected";
        if (ack.rejected != null)
            foreach (var item in ack.rejected)
                if (item != null && item.event_id == id)
                    return RouteValue(item.code) ? item.code : "event_rejected";
        if ((ack.accepted != null && Array.IndexOf(ack.accepted, id) >= 0) ||
            (ack.duplicate != null && Array.IndexOf(ack.duplicate, id) >= 0)) return null;
        return "event_rejected";
    }

    static T Fill<T>(Session s, T obj) where T : AppInfo
    {
        obj.game_id = s.game;
        obj.ripple_id = s.ripple;
        if (obj is Context context) context.install_id = s.install;
        obj.bundle_id = Application.identifier;
        obj.app_version = Application.version;
        obj.sdk_version = Version;
        obj.locale = s.locale;
#if UNITY_IOS
        obj.platform = "ios";
#else
        obj.platform = "android";
#endif
        return obj;
    }

    // Optional preview. Always create a fresh share from the server when the player taps.
    public static void Prefetch(string configId, Action<Preview,string> done, string scenarioId = "",
                                string channel = "", bool refresh = false)
    {
        var s = session ?? throw new InvalidOperationException("Call Init first");
        if (done == null) throw new ArgumentNullException(nameof(done));
        if (!ValidField(configId,20) || (!string.IsNullOrEmpty(scenarioId) && !ValidField(scenarioId,64)) ||
            (!string.IsNullOrEmpty(channel) && !ValidField(channel,64)))
        { done(null,"invalid_config"); return; }
#if !UNITY_IOS && !UNITY_ANDROID
        if (s.environment != Environment.Mock) { done(null,"select_mobile_target"); return; }
#endif
        var json = JsonUtility.ToJson(Fill(s,new Query {
            config_id=configId, scenario_id=scenarioId ?? "", channel=channel ?? ""
        }));
        if (!refresh && s.previewKey == json && s.previewUntil > Time.realtimeSinceStartup)
        { done(JsonUtility.FromJson<Preview>(JsonUtility.ToJson(s.preview)),null); return; }
        s.previewKey = null;
        int generation = ++s.previewGeneration;
        if (s.environment == Environment.Mock)
        {
            done(new Preview { config_id=configId, config_version="mock", card_id="demo", locale=s.locale,
                channels=new[]{SystemChannel}, card=new Card {title="Summit", share_copy="[RippleXA Demo] 一起组队吧！"} },null);
            return;
        }
        Post<Preview>(s.origin + "/v1/configs/resolve",json,null,(value,error) => {
            if (session != s) return;
            if (error != null || value == null || value.config_id != configId || Blank(value.config_version) ||
                Blank(value.card_id) || value.card == null || value.channels == null || value.channels.Length == 0)
            { done(null,error ?? "invalid_preview"); return; }
            // Default previews must be usable by Share. Explicit channels are diagnostic only.
            if (string.IsNullOrEmpty(channel) && Array.IndexOf(value.channels, SystemChannel) < 0)
            { done(null,"system_share_disabled"); return; }
            // A slower response must not replace a newer preview or revive an invalidated entry.
            if (generation == s.previewGeneration)
            {
                s.preview = JsonUtility.FromJson<Preview>(JsonUtility.ToJson(value));
                s.previewUntil = Time.realtimeSinceStartup + Math.Min(300, Math.Max(0, value.cache_ttl_seconds));
                s.previewKey = json;
            }
            done(value,null);
        });
    }

    public sealed class ShareOptions
    {
        public string ScenarioId, UserKey;
        public IDictionary<string,string> RouteArgs;
    }

    // JsonUtility cannot serialize dictionaries. Backend accepts only these ASCII identifiers.
    static bool RouteValue(string v) { return v != null && Regex.IsMatch(v, @"\A[A-Za-z0-9_-]{1,128}\z"); }
    static string RouteJson(IDictionary<string,string> args)
    {
        if (args == null || args.Count == 0) return "";
        if (args.Count > 10) return null;
        var pairs = new List<string>();
        foreach (var item in args)
        {
            if (!RouteValue(item.Key) || !RouteValue(item.Value)) return null;
            pairs.Add("\"" + item.Key + "\":\"" + item.Value + "\"");
        }
        return ",\"route_args\":{" + string.Join(",",pairs.ToArray()) + "}";
    }

    public static void Share(string configId, Action<Result> onResult = null)
    {
        ShareWithOptions(configId,null,onResult);
    }

    public static void ShareWithOptions(string configId, ShareOptions options, Action<Result> onResult = null)
    {
        Session s = session;
        if (s == null) throw new InvalidOperationException("Call RippleXA.Init first");
        var result = new Result { IsMock = s.environment == Environment.Mock };
        if (!ValidField(configId,20) || IsBusy)
        {
            Complete(result, "failed", !ValidField(configId,20) ? "invalid_config" : "busy", onResult);
            return;
        }
#if !UNITY_IOS && !UNITY_ANDROID
        if (!result.IsMock)
        {
            Complete(result, "failed", "select_mobile_target", onResult);
            return;
        }
#endif
        var extra = RouteJson(options?.RouteArgs);
        var scenario = options?.ScenarioId ?? "";
        var user = options?.UserKey ?? "";
        if (extra == null || (scenario != "" && !ValidField(scenario,64)) || (user != "" && !ValidField(user,128)))
        { Complete(result,"failed","invalid_options",onResult); return; }
        IsBusy = true;
        var req = Fill(s, new Create { config_id = configId, scenario_id = scenario, user_key = user, share_id = Id("sh_"), occurred_at = Now() });
        result.ShareId = req.share_id;
        Action<Reply, string> ready = (reply, error) =>
        {
            if (session != s) return;
            if (error != null || !Valid(req, reply))
            {
                IsBusy = false;
                s.previewGeneration++;
                s.previewKey = null;
                Complete(result, "failed", error ?? "invalid_share", onResult);
                return;
            }
            result.ConfigVersion = reply.config_version;
            result.RefCode = reply.ref_code;
            result.CardId = reply.card_id;
            string copy = Blank(reply.card.share_copy) ? reply.card.title : reply.card.share_copy;
            Present(copy, reply.share_url, status =>
            {
                if (session != s) return;
                IsBusy = false;
                if (!result.IsMock) Report(s, reply, status);
                Complete(result, status, status == "failed" ? "panel_unavailable" : null, onResult);
            });
        };
        if (result.IsMock)
        {
            // MOCK-ONLY: never call production or issue a real attribution link.
            string code = Id("mock_");
            ready(new Reply { config_id = configId, share_id = req.share_id, ref_code = code,
                config_version = "mock", card_id = "demo", channels = new[] { SystemChannel }, event_token = "mock",
                expires_at = DateTime.UtcNow.AddHours(1).ToString("o"),
                card = new Card { share_copy = "[RippleXA Demo] 一起组队吧！" },
                share_url = "https://share.example.com/s/" + code }, null);
            return;
        }
        string body = JsonUtility.ToJson(req);
        Post<Reply>(s.origin + "/v1/shares", body.Substring(0,body.Length-1) + extra + "}", null, ready);
    }

    static bool Valid(Create req, Reply r)
    {
        Uri link;
        DateTimeOffset expiry;
        return r != null && req.share_id == r.share_id && req.config_id == r.config_id &&
            !Blank(r.config_version) && !Blank(r.ref_code) && !Blank(r.card_id) && r.card != null &&
            !Blank(r.event_token) && r.event_token.IndexOfAny(new[] {'\r','\n'}) < 0 &&
            r.channels != null && Array.IndexOf(r.channels, SystemChannel) >= 0 &&
            Https(r.share_url, out link) &&
            DateTimeOffset.TryParse(r.expires_at, CultureInfo.InvariantCulture, DateTimeStyles.None, out expiry) &&
            expiry > DateTimeOffset.UtcNow;
    }

    static void Complete(Result r, string status, string error, Action<Result> callback)
    {
        r.Status = status;
        r.Error = error;
        if (callback != null) callback(r);
        else if (error != null) Debug.LogWarning("RippleXA: " + error);
    }

    // Never derive the credential destination from a link, response or suffix match.
    // Custom deployments keep events on their configured origin.
    internal static string EventsUrl(string origin)
    {
        return (origin == "https://sdk.ripplexa.com" ? "https://report.ripplexa.com" : origin)
               + "/v1/events";
    }

    static void Report(Session s, Reply reply, string status)
    {
        var item = new ShareEvent { share_id = reply.share_id, ref_code = reply.ref_code, result = status };
        var body = Fill(s, new Batch { events = new[] { item } });
        // Best effort until durable queue and retry policy are agreed.
        Post<Ack>(EventsUrl(s.origin), JsonUtility.ToJson(body), reply.event_token, (ack, error) =>
        {
            string failure = EventError(ack, item.event_id, error);
            if (failure != null) Debug.LogWarning("RippleXA: share_result " + failure);
#if RIPPLEXA_DIAGNOSTICS
            else Debug.Log("RippleXA: share_result " +
                (ack.accepted != null && Array.IndexOf(ack.accepted, item.event_id) >= 0 ? "accepted" : "duplicate"));
#endif
        });
    }

    [Serializable] sealed class Failure { public string code = ""; }
    static void Post<T>(string url, string json, string token, Action<T,string> done) where T : class
    {
        UnityWebRequest request = null;
        UnityWebRequestAsyncOperation op;
        try
        {
            request = new UnityWebRequest(url, "POST");
            request.timeout = 10;
            request.redirectLimit = 0;
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            if (token != null) request.SetRequestHeader("Authorization", "Bearer " + token);
            op = request.SendWebRequest();
        }
        catch (Exception)
        {
            if (request != null) request.Dispose();
            done(null, "request_setup");
            return;
        }
        op.completed += _ =>
        {
            T value = null;
            string error = null;
            try
            {
                if (request.result != UnityWebRequest.Result.Success ||
                    request.responseCode < 200 || request.responseCode >= 300)
                {
                    error = request.responseCode > 0 ? "http_" + request.responseCode : "network_error";
                    try {
                        var failure = JsonUtility.FromJson<Failure>(request.downloadHandler.text);
                        if (failure != null && RouteValue(failure.code)) error = failure.code;
                    } catch (Exception) { /* Non-JSON proxy response. */ }
                }
                else
                {
                    var raw = request.downloadHandler.text;
                    value = JsonUtility.FromJson<T>(raw);
                    if (value is Match matched && matched.route != null && RouteValue(matched.route.name))
                        matched.args = ReadArgs(raw);
                }
            }
            catch (Exception) { error = "invalid_json"; }
            finally { request.Dispose(); }
            done(value, error);
        };
    }

    public struct Attribution
    {
        public string Source, Status, Reason, AttributionId, RouteName, RefCode, ConfigId, ConfigVersion, CardId, LandingPageId, Channel, Conversion;
        public IDictionary<string,string> RouteArgs;
        public bool IsMock;
    }

    // Register before enabling collection. Never navigate automatically.
    public static event Action<Attribution> AttributionReceived;

    public static void EnableAttribution(string openHost, string shareHost,
                                         bool listenForLinks = true, bool readPlay = false, string openEndpoint = null)
    {
        var s = session;
        if (s == null) throw new InvalidOperationException("Call Init first");
        if (Uri.CheckHostName(openHost) != UriHostNameType.Dns ||
            Uri.CheckHostName(shareHost) != UriHostNameType.Dns)
            throw new ArgumentException("Expected trusted host names without paths");
        // Pin the exact endpoint supplied by the application, never a scheme from an incoming intent.
        if (openEndpoint != null)
        {
            Uri endpoint;
            if (openEndpoint.Length > 500 || !Uri.TryCreate(openEndpoint, UriKind.Absolute, out endpoint) ||
                !openEndpoint.Contains("://") || Blank(endpoint.Host) || endpoint.UserInfo.Length != 0 ||
                openEndpoint.IndexOfAny(new[] { '?', '#', '\\' }) >= 0 ||
                System.Text.RegularExpressions.Regex.IsMatch(openEndpoint, @"\s") ||
                System.Text.RegularExpressions.Regex.IsMatch(endpoint.Scheme,
                    @"^(http|ws|wss|ssh|sftp|ftps|itms|itms-services|facetime|geo|marketplace|chrome-extension|javascript|vbscript|data|file|intent|content|blob|about|tel|sms|mailto|market|itms-apps|ftp|chrome|android-app)$"))
                throw new ArgumentException("Expected trusted app endpoint without query or fragment");
        }
        s.openEndpoint = openEndpoint;
        s.openHost = openHost;
        s.shareHost = shareHost;
        Application.deepLinkActivated -= Incoming;
        if (listenForLinks)
        {
            Application.deepLinkActivated += Incoming;
            if (!s.coldChecked)
            {
                s.coldChecked = true;
                Incoming(Application.absoluteURL);
            }
        }
        if (readPlay) ReadPlayReferrer();
    }

    static void Incoming(string url) { HandleIncomingLink(url); }

    static bool SafeId(string value)
    {
        return !Blank(value) && value.Length <= 128 &&
            System.Text.RegularExpressions.Regex.IsMatch(value, @"\A[A-Za-z0-9_-]+\z");
    }

    public static bool HandleIncomingLink(string url)
    {
        var s = session;
        Uri uri;
        if (s == null || s.openHost == null || Blank(url) || url.Length > 8192) return false;
        if (s.openEndpoint != null && url.StartsWith(s.openEndpoint + "?", StringComparison.Ordinal))
        {
            if (url.IndexOf('#') >= 0 || url.IndexOf('\\') >= 0) return false;
            string click = null;
            foreach (string pair in url.Substring(s.openEndpoint.Length + 1).Split('&'))
            {
                int sep = pair.IndexOf('=');
                string key = Uri.UnescapeDataString(sep < 0 ? pair : pair.Substring(0, sep));
                if (!key.Equals("rx_click_id", StringComparison.OrdinalIgnoreCase)) continue;
                if (click != null || sep < 0 || key != "rx_click_id") return false;
                click = Uri.UnescapeDataString(pair.Substring(sep + 1));
            }
            if (!SafeId(click) || !click.StartsWith("clk_", StringComparison.Ordinal) || click.Length <= 4) return false;
            bool scheme = !s.openEndpoint.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
            return ReceiveLink(s, new Click { click_id = click }, "click:" + click, scheme);
        }
        if (!Https(url, out uri) || !uri.IsDefaultPort ||
            uri.Query.Length != 0 || uri.Fragment.Length != 0) return false;
        bool direct = uri.AbsolutePath.StartsWith("/s/", StringComparison.Ordinal);
        string prefix = direct ? "/s/" : "/a/";
        string host = direct ? s.shareHost : s.openHost;
        if (!uri.Host.Equals(host, StringComparison.OrdinalIgnoreCase) ||
            !uri.AbsolutePath.StartsWith(prefix, StringComparison.Ordinal) ||
            !url.Equals("https://" + host + uri.AbsolutePath, StringComparison.OrdinalIgnoreCase)) return false;
        string id = uri.AbsolutePath.Substring(3);
        if (!SafeId(id)) return false;
        ResolveRequest request = direct ? (ResolveRequest)new Direct { ref_code = id } : new Click { click_id = id };
        return ReceiveLink(s, request, (direct ? "ref:" : "click:") + id, false);
    }

    static bool ReceiveLink(Session s, ResolveRequest request, string key, bool scheme)
    {
        if (key == s.lastLink && Time.realtimeSinceStartup - s.lastTime < 2) return false;
        s.lastLink = key;
        s.lastTime = Time.realtimeSinceStartup;
        Fill(s, request);
        request.source = scheme ? "scheme" : request.platform == "ios" ? "universal_link" : "app_link";
        request.first_open = !scheme && s.first;
        Resolve(s, request);
        return true;
    }

    // Separate types omit unused properties in Unity JsonUtility.
    [Serializable] class ResolveRequest : Context
    {
        public string event_id = Id("evt_"), occurred_at = Now(), source;
        public bool first_open;
    }
    [Serializable] sealed class Direct : ResolveRequest { public string ref_code; }
    [Serializable] class Click : ResolveRequest { public string click_id; }
    [Serializable] sealed class Play : Click
    {
        public long referrer_click_timestamp_seconds, install_begin_timestamp_seconds;
    }
    [Serializable] sealed class Route { public string name = ""; }
    [Serializable] sealed class Match
    {
        public string status = "", reason = "", attribution_id = "", ref_code = "";
        public string config_id = "", config_version = "", channel = "", conversion = "", event_token = "";
        public string card_id = "", landing_page_id = "";
        public Route route = null;
        [NonSerialized] public IDictionary<string,string> args;
    }

    static void Notify(Session s, string source, string status, string reason, Match match = null)
    {
        if (session != s) return;
        AttributionReceived?.Invoke(new Attribution {
            IsMock = s.environment == Environment.Mock, Source = source,
            Status = status, Reason = reason, AttributionId = match?.attribution_id,
            RefCode = match?.ref_code, RouteName = match?.route?.name, RouteArgs = match?.args,
            CardId = match?.card_id, LandingPageId = match?.landing_page_id,
            ConfigId = match?.config_id, ConfigVersion = match?.config_version, Channel = match?.channel, Conversion = match?.conversion
        });
    }

    // The Go response uses a flat object of up to ten restricted ASCII pairs.
    static IDictionary<string,string> ReadArgs(string raw)
    {
        var result = new Dictionary<string,string>();
        var block = Regex.Match(raw, @"""args""\s*:\s*\{([^{}]*)\}");
        if (!block.Success || Blank(block.Groups[1].Value)) return result;
        foreach (var pair in block.Groups[1].Value.Split(','))
        {
            var item = Regex.Match(pair, @"\A\s*""([A-Za-z0-9_-]{1,128})""\s*:\s*""([A-Za-z0-9_-]{1,128})""\s*\z");
            if (!item.Success || result.Count == 10 || result.ContainsKey(item.Groups[1].Value))
                throw new FormatException();
            result.Add(item.Groups[1].Value,item.Groups[2].Value);
        }
        return result;
    }

    [Serializable] sealed class UserEvent
    {
        public string event_id = Id("evt_"), occurred_at = Now(), event_name, attribution_id, user_key;
    }
    [Serializable] sealed class UserBatch : Context { public UserEvent[] events; }
    public static void TrackEvent(string name, string userKey, Action<string> done)
    {
        var s = session ?? throw new InvalidOperationException("Call Init first");
        if (done == null) throw new ArgumentNullException(nameof(done));
        if ((name!="identify" && name!="register" && name!="tutorial") || !ValidField(userKey,128))
        { done("invalid_event"); return; }
        if (Blank(s.attributionToken)) { done("attribution_required"); return; }
        var e = new UserEvent {event_name=name, user_key=userKey, attribution_id=s.attributionId};
        var batch = Fill(s,new UserBatch {events=new[]{e}});
        Post<Ack>(EventsUrl(s.origin), JsonUtility.ToJson(batch), s.attributionToken,
            (ack, err) => done(EventError(ack, e.event_id, err)));
    }
    public static void ClearAttribution()
    {
        if (session == null) return;
        session.accountGeneration++;
        session.attributionToken = session.attributionId = null;
    }

    static void Resolve(Session s, ResolveRequest req)
    {
        bool play = req.source == "play_referrer";
        if (s.environment == Environment.Mock)
        {
            Notify(s, req.source, "mock", "captured");
            return;
        }
        int generation = s.accountGeneration;
        if (play) s.uploading = true;
        Post<Match>(s.origin + "/v1/attributions/resolve", JsonUtility.ToJson(req), null, (m, err) =>
        {
            if (play) s.uploading = false;
            if (generation != s.accountGeneration || s != session) return;
            if (m == null || !((m.status == "matched" && !Blank(m.attribution_id) &&
                               !Blank(m.event_token) && m.event_token.IndexOfAny(new[]{'\r','\n'}) < 0) ||
                               (m.status == "unmatched" && !Blank(m.reason))))
            {
                Notify(s, req.source, "failed", err ?? "invalid_response");
                return;
            }
            if (m.status == "matched")
            {
                s.attributionId = m.attribution_id;
                s.attributionToken = m.event_token;
            }
            if (play) SavePlay(s, "done");
            Notify(s, req.source, m.status, m.reason, m.status == "matched" ? m : null);
        });
    }

    // Store only the extracted ID and request metadata, never the full referrer.
    static void SavePlay(Session s, string state)
    {
        PlayerPrefs.SetString("RippleXA.play." + s.install, state);
        PlayerPrefs.Save();
    }

    static bool ResumePlay(Session s)
    {
        if (s.environment == Environment.Mock) return false;
        if (s.uploading) return true;
        string state = PlayerPrefs.GetString("RippleXA.play." + s.install, "");
        if (state == "done") return true;
        if (Blank(state)) return false;
        Play pending;
        try { pending = JsonUtility.FromJson<Play>(state); }
        catch (Exception) { return false; }
        if (pending == null || !SafeId(pending.click_id) || pending.install_id != s.install ||
            pending.ripple_id != s.ripple || pending.game_id != s.game ||
            pending.source != "play_referrer" || !pending.first_open) return false;
        Resolve(s, pending);
        return true;
    }

    public static bool HandlePlayReferrer(string raw, long clickSeconds = 0, long installSeconds = 0)
    {
        var s = session;
        if (s == null) throw new InvalidOperationException("Call Init first");
#if !UNITY_ANDROID
        if (s.environment != Environment.Mock) return false;
#endif
        if (ResumePlay(s) || Blank(raw) || raw.Length > 8192) return false;
        string id = null;
        foreach (string part in raw.TrimStart('?').Split('&'))
        {
            int equals = part.IndexOf('=');
            string key = Uri.UnescapeDataString(equals < 0 ? part : part.Substring(0, equals));
            if (key != "rx_click_id") continue;
            if (id != null || equals < 0) return false;
            id = Uri.UnescapeDataString(part.Substring(equals + 1));
        }
        if (!SafeId(id)) return false;
        if (clickSeconds > installSeconds) clickSeconds = 0;
        var req = Fill(s, new Play { source = "play_referrer", first_open = true, click_id = id,
            referrer_click_timestamp_seconds = Math.Max(0, clickSeconds),
            install_begin_timestamp_seconds = Math.Max(0, installSeconds) });
        if (s.environment != Environment.Mock) SavePlay(s, JsonUtility.ToJson(req));
        Resolve(s, req);
        return true;
    }

    public static void ReadPlayReferrer()
    {
        var s = session;
        if (s == null) throw new InvalidOperationException("Call Init first");
#if UNITY_ANDROID && !UNITY_EDITOR
        if (s.environment != Environment.Mock)
        {
            if (ResumePlay(s) || s.reader != null) return;
            try
            {
                s.reader = new PlayReader(s);
                s.reader.Start();
            }
            catch (Exception)
            {
                if (s.reader != null) s.reader.Close();
                Notify(s, "play_referrer", "failed", "play_library_unavailable");
            }
            return;
        }
#endif
        Notify(s, "play_referrer", "unsupported", "use_manual_input");
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    // OPTIONAL: Google's official Gradle dependency, no bundled AAR.
    sealed class PlayReader : AndroidJavaProxy
    {
        const string Package = "com.android.installreferrer.api.";
        readonly Session owner;
        readonly System.Threading.SynchronizationContext main;
        AndroidJavaObject client;

        public PlayReader(Session s) : base(Package + "InstallReferrerStateListener")
        {
            owner = s;
            main = System.Threading.SynchronizationContext.Current;
        }

        public void Start()
        {
            if (main == null) throw new InvalidOperationException();
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var api = new AndroidJavaClass(Package + "InstallReferrerClient"))
            using (var builder = api.CallStatic<AndroidJavaObject>("newBuilder", activity))
                client = builder.Call<AndroidJavaObject>("build");
            client.Call("startConnection", this);
            Timeout();
        }

        async void Timeout()
        {
            await System.Threading.Tasks.Task.Delay(5000);
            if (owner.reader == this) Finish(-2);
        }

        [UnityEngine.Scripting.Preserve]
        public void onInstallReferrerSetupFinished(int code) { main.Post(_ => Finish(code), null); }
        [UnityEngine.Scripting.Preserve]
        public void onInstallReferrerServiceDisconnected() { main.Post(_ => Finish(-1), null); }

        public void Close()
        {
            owner.reader = null;
            if (client == null) return;
            try { client.Call("endConnection"); }
            catch (Exception) { }
            client.Dispose();
            client = null;
        }

        void Finish(int code)
        {
            if (owner.reader != this) return;
            string raw = null;
            long click = 0, install = 0;
            try
            {
                if (code == 0)
                {
                    using (var info = client.Call<AndroidJavaObject>("getInstallReferrer"))
                    {
                        raw = info.Call<string>("getInstallReferrer");
                        click = info.Call<long>("getReferrerClickTimestampSeconds");
                        install = info.Call<long>("getInstallBeginTimestampSeconds");
                    }
                }
            }
            catch (Exception) { code = -1; }
            finally { Close(); }
            if (session != owner || ResumePlay(owner)) return;
            if (code != 0)
            {
                Notify(owner, "play_referrer", "failed", code == -2 ? "timeout" : "service_unavailable");
                return;
            }
            if (!HandlePlayReferrer(raw, click, install))
            {
                SavePlay(owner, "done");
                Notify(owner, "play_referrer", "unmatched", "no_referrer");
            }
        }
    }
#endif

    static void Present(string text, string url, Action<string> done)
    {
#if UNITY_EDITOR
        UnityEditor.EditorUtility.DisplayDialog("RippleXA • Preview", text + "\n" + url, "Close");
        done("unknown");
#elif UNITY_ANDROID
        var context = System.Threading.SynchronizationContext.Current;
        if (context == null) { done("failed"); return; }
        try
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    string status = "failed";
                    try
                    {
                        using (var p = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                        using (var a = p.GetStatic<AndroidJavaObject>("currentActivity"))
                        using (var intents = new AndroidJavaClass("android.content.Intent"))
                        using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"))
                        {
                            intent.Call<AndroidJavaObject>("setType", "text/plain").Dispose();
                            intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT",
                                Blank(text) ? url : text + "\n" + url).Dispose();
                            using (var chooser = intents.CallStatic<AndroidJavaObject>("createChooser", intent, "Share"))
                                a.Call("startActivity", chooser);
                            status = "unknown"; // No evidence of delivery or target selection.
                        }
                    }
                    catch (Exception) { status = "failed"; }
                    context.Post(_ => done(status), null);
                }));
        }
        catch (Exception) { done("failed"); }
#elif UNITY_IOS
        iosCallback = done;
        try { RXALitePresent(text ?? "", url, OnIosResult); }
        catch (Exception) { iosCallback = null; done("failed"); }
#else
        done("failed");
#endif
    }

#if UNITY_IOS && !UNITY_EDITOR
    delegate void NativeResult(int code);
    static Action<string> iosCallback;
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void RXALitePresent(string text, string url, NativeResult callback);

    [AOT.MonoPInvokeCallback(typeof(NativeResult))]
    static void OnIosResult(int code)
    {
        var done = iosCallback;
        iosCallback = null;
        try { if (done != null) done(code == 1 ? "dispatched" : code == 0 ? "cancelled" : "failed"); }
        catch (Exception e) { Debug.LogException(e); }
    }
#endif
}

#if UNITY_EDITOR && UNITY_IOS
// iOS export only. The complete native source below is compiled into UnityFramework.
// No downloaded code, precompiled plugin, entitlement or Info.plist changes.
internal static class RippleXAIosExport
{
    [UnityEditor.Callbacks.PostProcessBuild(100)]
    public static void WriteBridge(UnityEditor.BuildTarget target, string root)
    {
        if (target != UnityEditor.BuildTarget.iOS) return;
        const string relative = "Libraries/RippleXALite.mm";
        string file = System.IO.Path.Combine(root, relative);
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file));
        System.IO.File.WriteAllText(file, Bridge);
        string path = UnityEditor.iOS.Xcode.PBXProject.GetPBXProjectPath(root);
        var project = new UnityEditor.iOS.Xcode.PBXProject();
        project.ReadFromFile(path);
        string guid = project.FindFileGuidByProjectPath(relative);
        if (string.IsNullOrEmpty(guid))
            guid = project.AddFile(relative, relative, UnityEditor.iOS.Xcode.PBXSourceTree.Source);
        string framework = project.GetUnityFrameworkTargetGuid();
        project.RemoveFileFromBuild(framework, guid);
        project.AddFileToBuild(framework, guid);
        project.WriteToFile(path);
    }

    const string Bridge = @"
" + "#import " + @"<UIKit/UIKit.h>
extern ""C"" UIViewController *UnityGetGLViewController(void);
extern ""C"" void RXALitePresent(const char *text, const char *url, void (*done)(int)) {
    NSString *copyText = [NSString stringWithUTF8String:text];
    NSURL *link = [NSURL URLWithString:[NSString stringWithUTF8String:url]];
    dispatch_async(dispatch_get_main_queue(), ^{
        UIViewController *host = UnityGetGLViewController();
        if (!link || !host.view.window || host.presentedViewController ||
            host.isBeingDismissed || UIApplication.sharedApplication.applicationState != UIApplicationStateActive) {
            done(-1);
            return;
        }
        NSArray *items = copyText.length ? @[copyText, link] : @[link];
        UIActivityViewController *panel = [[UIActivityViewController alloc]
            initWithActivityItems:items applicationActivities:nil];
        UIPopoverPresentationController *popover = panel.popoverPresentationController;
        if (popover) {
            CGRect b = host.view.bounds;
            popover.sourceView = host.view;
            popover.sourceRect = CGRectMake(CGRectGetMidX(b), CGRectGetMidY(b), 1, 1);
            popover.permittedArrowDirections = 0;
        }
        panel.completionWithItemsHandler = ^(UIActivityType type, BOOL completed, NSArray *items, NSError *error) {
            int code = error ? -1 : (completed ? 1 : 0);
            dispatch_async(dispatch_get_main_queue(), ^{ done(code); });
        };
        [host presentViewController:panel animated:YES completion:nil];
" + "#if !__has_feature(objc_arc)" + @"
        [panel release];
" + "#endif" + @"
    });
}
";
}
#endif
