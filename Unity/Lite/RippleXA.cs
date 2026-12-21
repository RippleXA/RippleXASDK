// RippleXA Unity Lite. Copy this file into Assets (outside Editor).
// CONTRACT-DRAFT: SHARE-SDK.md v1. No embedded credentials or production host.
using System;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public static class RippleXA
{
    public enum Environment { Mock, Sandbox, Production }
    public const string Version = "0.1.0";
    public static bool IsInitialized { get { return session != null; } }
    public static bool IsBusy { get; private set; }

    public struct Result
    {
        public string ShareId, RefCode, CardId, Status, Error;
        public bool IsMock;
    }

    sealed class Session
    {
        public string game, ripple, install, origin, locale;
        public Environment environment;
        public string openHost, shareHost, lastLink;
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
        if (Blank(gameId) || Blank(rippleId) || !Enum.IsDefined(typeof(Environment), environment))
            throw new ArgumentException("Invalid gameId, rippleId or environment");
        string origin = null;
        if (environment != Environment.Mock)
        {
            // CONTRACT-DRAFT: supply a trusted HTTPS origin until deployment hosts are fixed.
            Uri uri;
            if (!Https(apiOrigin, out uri) || uri.AbsolutePath != "/" ||
                uri.Query.Length != 0 || uri.Fragment.Length != 0)
                throw new ArgumentException("Expected HTTPS API origin", "apiOrigin");
            origin = uri.GetLeftPart(UriPartial.Authority);
        }
        else if (!Blank(apiOrigin)) throw new ArgumentException("Mock cannot use an API origin");

        if (Blank(locale)) locale = CultureInfo.CurrentUICulture.Name;
        if (Blank(locale)) locale = "und";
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

    static bool Blank(string s) { return string.IsNullOrWhiteSpace(s); }
    static string Id(string prefix) { return prefix + Guid.NewGuid().ToString("N"); }
    static string Now() { return DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture); }
    static bool Https(string value, out Uri uri)
    {
        return Uri.TryCreate(value, UriKind.Absolute, out uri) && uri.Scheme == "https" &&
               uri.Host.Length > 0 && uri.UserInfo.Length == 0;
    }

    // CONTRACT-DRAFT: wire objects and paths. Keep credentials out of public Result.
    [Serializable] class Context
    {
        public string game_id, ripple_id, bundle_id, app_version, sdk_version, locale, platform, install_id;
    }
    [Serializable] sealed class Create : Context
    {
        public string config_id, share_id, occurred_at, channel = "system";
    }
    [Serializable] sealed class Card { public string share_copy = "", title = ""; }
    [Serializable] sealed class Reply
    {
        public string config_id = "", share_id = "", ref_code = "", card_id = "";
        public string share_url = "", event_token = "", expires_at = "";
        public string[] channels = null;
        public Card card = null;
    }
    [Serializable] sealed class ShareEvent
    {
        public string event_id = Id("evt_"), occurred_at = Now(), event_name = "share_result";
        public string share_id, ref_code, result;
    }
    [Serializable] sealed class Batch : Context { public ShareEvent[] events; }
    [Serializable] sealed class Ack { public string[] accepted = null, duplicate = null; }

    static T Fill<T>(Session s, T obj) where T : Context
    {
        obj.game_id = s.game;
        obj.ripple_id = s.ripple;
        obj.install_id = s.install;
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

    public static void Share(string configId, Action<Result> onResult = null)
    {
        Session s = session;
        if (s == null) throw new InvalidOperationException("Call RippleXA.Init first");
        var result = new Result { IsMock = s.environment == Environment.Mock };
        if (Blank(configId) || IsBusy)
        {
            Complete(result, "failed", Blank(configId) ? "invalid_config" : "busy", onResult);
            return;
        }
#if !UNITY_IOS && !UNITY_ANDROID
        if (!result.IsMock)
        {
            Complete(result, "failed", "select_mobile_target", onResult);
            return;
        }
#endif
        IsBusy = true;
        var req = Fill(s, new Create { config_id = configId, share_id = Id("sh_"), occurred_at = Now() });
        result.ShareId = req.share_id;
        Action<Reply, string> ready = (reply, error) =>
        {
            if (session != s) return;
            if (error != null || !Valid(req, reply))
            {
                IsBusy = false;
                Complete(result, "failed", error ?? "invalid_share", onResult);
                return;
            }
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
                card_id = "demo", channels = new[] { "system" }, event_token = "mock",
                expires_at = DateTime.UtcNow.AddHours(1).ToString("o"),
                card = new Card { share_copy = "[RippleXA Demo] 一起组队吧！" },
                share_url = "https://share.example.com/s/" + code }, null);
            return;
        }
        Post<Reply>(s.origin + "/v1/shares", JsonUtility.ToJson(req), null, ready);
    }

    static bool Valid(Create req, Reply r)
    {
        Uri link;
        DateTimeOffset expiry;
        return r != null && req.share_id == r.share_id && req.config_id == r.config_id &&
            !Blank(r.ref_code) && !Blank(r.card_id) && r.card != null &&
            !Blank(r.event_token) && r.event_token.IndexOfAny(new[] {'\r','\n'}) < 0 &&
            r.channels != null && Array.IndexOf(r.channels, "system") >= 0 &&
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

    static void Report(Session s, Reply reply, string status)
    {
        var item = new ShareEvent { share_id = reply.share_id, ref_code = reply.ref_code, result = status };
        var body = Fill(s, new Batch { events = new[] { item } });
        // CONTRACT-DRAFT: best effort until durable queue and retry policy are agreed.
        Post<Ack>(s.origin + "/v1/events", JsonUtility.ToJson(body), reply.event_token, (ack, error) =>
        {
            if (ack == null || !(Array.IndexOf(ack.accepted ?? new string[0], item.event_id) >= 0 ||
                                 Array.IndexOf(ack.duplicate ?? new string[0], item.event_id) >= 0))
                Debug.LogWarning("RippleXA: event not acknowledged");
        });
    }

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
                    request.responseCode < 200 || request.responseCode >= 300) error = "request_failed";
                else value = JsonUtility.FromJson<T>(request.downloadHandler.text);
            }
            catch (Exception) { error = "invalid_json"; }
            finally { request.Dispose(); }
            done(value, error);
        };
    }

    public struct Attribution
    {
        public string Source, Status, Reason, AttributionId, RouteName, RefCode;
        public bool IsMock;
    }

    // Register before enabling collection. Never navigate automatically.
    public static event Action<Attribution> AttributionReceived;

    public static void EnableAttribution(string openHost, string shareHost,
                                         bool listenForLinks = true, bool readPlay = false)
    {
        var s = session;
        if (s == null) throw new InvalidOperationException("Call Init first");
        if (Uri.CheckHostName(openHost) != UriHostNameType.Dns ||
            Uri.CheckHostName(shareHost) != UriHostNameType.Dns)
            throw new ArgumentException("Expected trusted host names without paths");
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
        return !Blank(value) && value.Length <= 256 &&
            System.Text.RegularExpressions.Regex.IsMatch(value, @"\A[A-Za-z0-9_-]+\z");
    }

    public static bool HandleIncomingLink(string url)
    {
        var s = session;
        Uri uri;
        if (s == null || s.openHost == null || !Https(url, out uri) || !uri.IsDefaultPort ||
            uri.Query.Length != 0 || uri.Fragment.Length != 0) return false;
        bool direct = uri.AbsolutePath.StartsWith("/s/", StringComparison.Ordinal);
        string prefix = direct ? "/s/" : "/a/";
        string host = direct ? s.shareHost : s.openHost;
        if (!uri.Host.Equals(host, StringComparison.OrdinalIgnoreCase) ||
            !uri.AbsolutePath.StartsWith(prefix, StringComparison.Ordinal) ||
            !url.Equals("https://" + host + uri.AbsolutePath, StringComparison.OrdinalIgnoreCase)) return false;
        string id = uri.AbsolutePath.Substring(3);
        if (!SafeId(id)) return false;
        if (url == s.lastLink && Time.realtimeSinceStartup - s.lastTime < 2) return false;
        s.lastLink = url;
        s.lastTime = Time.realtimeSinceStartup;
        ResolveRequest request = direct ? (ResolveRequest)new Direct { ref_code = id } : new Click { click_id = id };
        Fill(s, request);
        request.source = request.platform == "ios" ? "universal_link" : "app_link";
        request.first_open = s.first;
        Resolve(s, request);
        return true;
    }

    // CONTRACT-DRAFT: separate types omit unused properties in Unity JsonUtility.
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
        public Route route = null;
    }

    static void Notify(Session s, string source, string status, string reason, Match match = null)
    {
        if (session != s) return;
        AttributionReceived?.Invoke(new Attribution {
            IsMock = s.environment == Environment.Mock, Source = source,
            Status = status, Reason = reason, AttributionId = match?.attribution_id,
            RefCode = match?.ref_code, RouteName = match?.route?.name
        });
    }

    static void Resolve(Session s, ResolveRequest req)
    {
        bool play = req.source == "play_referrer";
        if (s.environment == Environment.Mock)
        {
            Notify(s, req.source, "mock", "captured");
            return;
        }
        if (play) s.uploading = true;
        Post<Match>(s.origin + "/v1/attributions/resolve", JsonUtility.ToJson(req), null, (m, err) =>
        {
            if (play) s.uploading = false;
            if (m == null || !((m.status == "matched" && !Blank(m.attribution_id)) ||
                               (m.status == "unmatched" && !Blank(m.reason))))
            {
                Notify(s, req.source, "failed", err ?? "invalid_response");
                return;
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
