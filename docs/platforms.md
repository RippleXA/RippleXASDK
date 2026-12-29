# 已安装回流与平台配置

## Unity 工程

已验证 Unity 6000.7.1f1，其他版本需自行编译验证。安装对应平台的 Build Support。将脚本放到运行时程序集，使用 asmdef 时让调用方引用该程序集。在 Player Settings 核对 Application Identifier，切换到目标移动平台后再做联网测试。

## 选择一种打开方式

以下配置作用于**接收包体**。先在活动的目标包体里加入它，发布后重新生成邀请。接收端用自己的 Ripple ID 初始化。

|落地页打开方式|系统注册|代码中的 Endpoint|
|---|---|---|
|自定义 Scheme|Android 注册 mygame 和主机 share，iOS 注册 mygame|`"mygame://share"`|
|平台默认 HTTPS|关联 open.ripplexa.com 的 /a/ 路径前缀|`null`|
|自定义 HTTPS|关联 open.example.com 的 /invite 路径|`"https://open.example.com/invite"`|

## 完整接收组件

将下方代码保存为 `InviteReceiver.cs`，挂到首场景独立的根对象。沿用 [快速开始](../Unity/Lite/README.md#快速开始) 中 Awake 的初始化。若授权在 Start 之后才完成，请在初始化后再启用该组件。示例选择 Scheme，请将 Endpoint 换成你的入口。域名参数使用部署方分配的默认唤起域和分享域。

```csharp
using UnityEngine;

public sealed class InviteReceiver : MonoBehaviour
{
    const string Endpoint = "mygame://share";
    static InviteReceiver active;

    void Start()
    {
        if (active != null) return;
        active = this;
        DontDestroyOnLoad(gameObject);
        RippleXA.AttributionReceived += Receive;
        RippleXA.EnableAttribution("open.ripplexa.com", "share.ripplexa.com",
            listenForLinks: true, readPlay: false, openEndpoint: Endpoint);
    }

    void Receive(RippleXA.Attribution a)
    {
        if (a.IsMock) return;
        Debug.Log(a.Source + " " + a.Status + " " + a.Reason);
        if (a.Status != "matched") return;
        Debug.Log("Invite version " + a.ConfigVersion);
        // 需要进房时，将邀请交给游戏服务端校验权限。
    }

    void OnDestroy()
    {
        if (active != this) return;
        RippleXA.AttributionReceived -= Receive;
        active = null;
    }
}
```

只在启动流程初始化一次。游戏会重新加载首场景时，给原有 Init 调用加上 `if (!RippleXA.IsInitialized)`。需要同时读取安装来源时，按 [Play 首装](play.md) 修改这个组件。

## 自定义 Scheme 回流

1. 选择应用独有协议名，在 Console 游戏授权中登记，例如 `mygame`。目标包体的唤起地址填写 `mygame://share`。示例中的协议名需全部替换。
2. Android 在实际启动 Activity 内单独增加下方过滤器。iOS 在主应用 Target 的 URL Types 注册 URL Scheme `mygame`。只使用 Scheme 时无需配置 HTTPS 域名关联。
3. 初始化后先订阅回调，再调用 `RippleXA.EnableAttribution("open.ripplexa.com", "share.ripplexa.com", true, false, "mygame://share");`。第四个参数用于 Google Play 采集，未集成时设为 false。
4. 分别测试冷启动与热启动。仅信任服务端匹配结果，Scheme 可能被其他应用注册。浏览器拦截时用系统浏览器打开落地页并主动点开游戏。

```xml
<intent-filter>
  <action android:name="android.intent.action.VIEW" />
  <category android:name="android.intent.category.DEFAULT" />
  <category android:name="android.intent.category.BROWSABLE" />
  <data android:scheme="mygame" android:host="share" />
</intent-filter>
```

## Android

系统分享使用系统选择器，不需要安装社交 SDK。使用 HTTPS 回流时配置 Android App Links。在实际 Unity 启动 Activity 内添加以下过滤器，替换为已获授权并部署关联文件的域名。保留原有启动过滤器，检查最终合并的 Manifest。

```xml
<intent-filter android:autoVerify="true">
  <action android:name="android.intent.action.VIEW" />
  <category android:name="android.intent.category.DEFAULT" />
  <category android:name="android.intent.category.BROWSABLE" />
  <data android:scheme="https" android:host="open.ripplexa.com" android:pathPrefix="/a/" />
</intent-filter>
```

域名管理方需在 /.well-known/assetlinks.json 配置应用包名与实际签名证书 SHA-256。使用 Play App Signing 时核对应用签名证书。若另需直接处理分享域，单独为对应主机和 /s/ 配置过滤器及关联文件。确认 Unity 能收到 Application.absoluteURL 和 deepLinkActivated。

安装来源另按 [Google Play Install Referrer](../Unity/Lite/README.md#google-play-install-referrer) 添加依赖，或转交已有采集器的结果。侧载 APK 不能验证 Play 商店首装链路。

## iOS

导出 Xcode 时核查 Libraries/RippleXALite.mm 已加入 UnityFramework。仅使用自定义 Scheme 时，按上方 URL Types 配置并将 Play 采集设为 false。使用 Universal Links 时才打开 Associated Domains 能力，加入 `applinks:open.ripplexa.com`。若需直接打开分享链接，另加实际分享主机。核对签名和描述文件包含该能力。

域名管理方需提供 /.well-known/apple-app-site-association，匹配应用标识和授权路径。签名安装后从其他应用点开真实链接，分别测试应用未运行和后台运行。从 App Store 安装后没有邀请线索时无法自动恢复原邀请。

## 自定义 HTTPS 的路径差异

以 `https://open.example.com/invite` 为例，Android 将上述 HTTPS 过滤器的 data 元素替换成下行。iOS 使用 `applinks:open.example.com` 并在关联文件中允许 `/invite`。两个系统都需要在该域名部署对应关联文件。

```xml
<data android:scheme="https" android:host="open.example.com" android:path="/invite" />
```

真实按钮地址形如 `https://open.example.com/invite?rx_click_id=clk_…`。Endpoint 仅填问号前的部分，大小写、路径与末尾斜杠必须一致。点击标识由落地页生成，不要把示例值写入代码。

## 验收顺序

先按 [双机验收](qa.md) 核对每一步。版本验证范围见 [验证记录](../Unity/Lite/README.md#验证记录)。测试时记录平台、构建版本、ConfigVersion 和脱敏后的状态。顺序检查系统面板、接收端消息、卡片、浏览器落地页、应用打开及 matched 回调。浏览器停留时先排查域名关联和签名，应用已打开但未匹配时再查来源格式与目标包。
