# Google Play 首装归因

验证目标是好友从邀请页进入 Google Play，安装并首次打开游戏，游戏收到与原邀请对应的匹配结果。只验证已安装用户时，直接看 [已安装回流](platforms.md)。

## 1. 准备接收包体

- 将 Android 包加入活动目标包体，确认下载按钮指向该包的 Google Play 详情页。重新发布后使用新链接。
- 设备未安装目标包，当前 Play 账号能访问对应版本。内部测试请先接受邀请，确认商店可见，再从分享页进入。
- 在宿主模块的 Gradle dependencies 中加入下行。已有该依赖时直接复用，检查最终构建产物。

```gradle
implementation 'com.android.installreferrer:installreferrer:2.2'
```

启用混淆时加入 `-keep class com.android.installreferrer.api.** { *; }`。仅转交已有采集器结果时可跳过 SDK 主动读取配置。

## 2. 选择一种读取方式

**已有 InviteReceiver**　保留监听和 Endpoint。把 [接收组件](platforms.md) 中的 `readPlay: false` 改成 `readPlay: Application.platform == RuntimePlatform.Android`，不要再挂下面的脚本。

**只测 Play 首装**　将以下代码保存为 `PlayInvite.cs`，挂到启动时创建一次的常驻对象。沿用 [快速开始](../Unity/Lite/README.md#快速开始) 的初始化，确保获得授权且 Init 完成后再启用。此模式不接收链接。

```csharp
using UnityEngine;

public sealed class PlayInvite : MonoBehaviour
{
    void Start()
    {
        if (Application.platform != RuntimePlatform.Android) return;
        RippleXA.AttributionReceived += OnResult;
        RippleXA.EnableAttribution("open.ripplexa.com", "share.ripplexa.com",
            listenForLinks: false, readPlay: true);
    }

    void OnResult(RippleXA.Attribution a)
    {
        if (a.IsMock || a.Source != "play_referrer") return;
        Debug.Log(a.Source + " " + a.Status + " " + a.Reason);
        if (a.Status == "matched") Debug.Log("Invite version " + a.ConfigVersion);
    }

    void OnDestroy()
    {
        RippleXA.AttributionReceived -= OnResult;
    }
}
```

**已有采集器**　保留事件订阅，设 `readPlay: false`。在宿主的读取成功回调中转交内层查询串，如 `rx_click_id=clk_…`。不要传整个商店 URL 或外层 referrer 参数。时间戳单位为秒，未取得时可省略。

```csharp
bool accepted = RippleXA.HandlePlayReferrer(raw, clickSeconds, installSeconds);
if (!accepted) Debug.LogWarning("本次输入未创建新的解析请求");
```

## 3. 验收首次启动

1. 发送端创建新邀请。接收端点开邀请，在落地页点下载，让商店完成安装。不要中途搜索应用或改用本地 APK。
2. 从商店点打开，完成授权。确认回调来自 `play_referrer`，状态为 `matched`，按 [双机验收](qa.md) 核对邀请。
3. `no_referrer` 时先查是否从带安装来源的按钮进入 Play。`play_library_unavailable` 时查依赖和混淆。`timeout` 或 `service_unavailable` 时检查 Play 服务，再调用 `RippleXA.ReadPlayReferrer()` 重试。无需每次切回前台都读取。

iOS 不走此流程。从 App Store 安装后若没有邀请信息，可让用户重新点开原邀请，单独验证已安装回流。
