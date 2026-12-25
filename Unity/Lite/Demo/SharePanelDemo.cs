using UnityEngine;

// Optional standalone sample. Drop the prefab into an empty scene.
public sealed class SharePanelDemo : MonoBehaviour
{
    public string configId = "cfg_invite";
    public string scenarioId = "scn_invite";
    private string status = "Loading preview...";
    private bool canShare;

    void Start()
    {
        if (!RippleXA.IsInitialized)
            RippleXA.Init("g_demo", "p_demo", RippleXA.Environment.Mock);
        else
        {
            Debug.LogWarning("RippleXA Demo needs a standalone scene.");
            enabled = false;
            return;
        }
        RippleXA.AttributionReceived += OnSource;
        RippleXA.EnableAttribution("open.example.com", "share.example.com");
        RippleXA.Prefetch(configId, (preview, error) =>
        {
            canShare = error == null && preview?.channels != null &&
                System.Array.IndexOf(preview.channels, "system") >= 0;
            status = error ?? (canShare ? "Ready / " + preview.config_version : "system unavailable");
        }, scenarioId);
    }

    void OnDestroy() { RippleXA.AttributionReceived -= OnSource; }
    void OnSource(RippleXA.Attribution a) { status = a.Source + " / " + a.Status; }

    void OnGUI()
    {
        var previous = GUI.matrix;
        float scale = Mathf.Min(Screen.width / 360f, Screen.height / 300f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float y = Screen.height / scale / 2 - 126;
        float x = Screen.width / scale / 2 - 152;
        GUI.Box(new Rect(x, y, 304, 252), "RippleXA Lite  /  MOCK");
        GUI.Label(new Rect(x + 20, y + 35, 264, 26), configId);
        var previousEnabled = GUI.enabled;
        GUI.enabled = previousEnabled && canShare && !RippleXA.IsBusy;
        if (GUI.Button(new Rect(x + 20, y + 65, 264, 54),
                       RippleXA.IsBusy ? "Opening..." : "Share invite") && !RippleXA.IsBusy)
        {
            status = "Opening...";
            RippleXA.ShareWithOptions(configId, new RippleXA.ShareOptions { ScenarioId = scenarioId },
                r => status = r.Error ?? r.Status);
        }
        GUI.enabled = previousEnabled;
        if (GUI.Button(new Rect(x + 20, y + 130, 128, 45), "Deep Link"))
            RippleXA.HandleIncomingLink("https://open.example.com/a/clk_demo");
        if (GUI.Button(new Rect(x + 156, y + 130, 128, 45), "Referrer"))
            RippleXA.HandlePlayReferrer("rx_click_id=clk_demo");
        GUI.Label(new Rect(x + 20, y + 188, 264, 42), "Result: " + status);
        GUI.matrix = previous;
    }
}
