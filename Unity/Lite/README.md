# RippleXA Unity Lite 0.2.4 接入指南

[返回 SDK 首页](../../README.md) · [下载源码](RippleXA.cs) · [示例脚本](Demo/SharePanelDemo.cs) · [更新记录](../../CHANGELOG.md)

Lite 将分享文案和链接交给 Android 或 iOS 系统面板，并在接收方打开游戏后解析邀请来源。复制一个 C# 文件即可接入核心功能。示例 Prefab、Play 来源读取与业务事件可按需选用。

> [!IMPORTANT]
> 从 0.2.1 升级时替换 RippleXA.cs 即可，原有初始化参数不变。正式 API 使用 `https://sdk.ripplexa.com`，客户端事件自动发送到 `https://report.ripplexa.com`。请放通两个 HTTPS 域名。
>
> HTTPS 唤起需要域名关联，Scheme 需要系统注册和可信入口。请在真机核对归因回调。

## 快速开始

接入前请阅读 [SDK 使用许可](../../LICENSE.md) 与 [数据与隐私](../../docs/privacy.md)。遇到问题可按 [错误排查](README.md#错误排查) 自检。

还没有已发布活动？先看[从创建游戏到发布活动](https://console.ripplexa.com/#/docs?topic=integration)。已有活动只想发送邀请时，完成本页即可，无需添加 Play 依赖或注册回流地址。

初始化会创建或读取本地安装标识。如果游戏要求先获得授权，请将下方 Awake 中的初始化移到授权成功后，在此之前禁用分享按钮。

### 1. 取得当前包体的接入代码

首次接入直接连接正式服务。请使用自己的测试活动和测试收件人。单击分享会创建真实邀请。

1. 在 Console 启用游戏，登记发送包体，创建分享卡片并发布落地页。创建分享活动，关联这张卡片、落地页和发送包体，发布活动。
2. 打开 [首次接入](https://console.ripplexa.com/#/dev/quickstart)，选择游戏、当前安装包、已发布活动和适用场景。点击「验证配置」，确认返回的版本和卡片标题正确。预取不创建分享。
3. 点击「复制代码」获取已填好参数的脚本。专属部署请使用自己的 Console 和分配的 SDK 源站。

| 脚本中的值 | 在 Console 哪里找 | 怎么填 |
| --- | --- | --- |
| `GAME_ID` | 首次接入 → 游戏 · Game ID | `Init` 的第一个参数。填写游戏 ID，不填游戏名称或密钥 |
| `RIPPLE_ID` | 首次接入 → 移动包体 · Ripple ID | `Init` 的第二个参数。填写当前运行游戏的**发送包体 ID**。Android 和 iOS 分别选择。包名、Bundle ID、商店 ID 都不能代替它 |
| `CONFIG_ID` | 首次接入 → 活动 · Config ID | 填写已关联该发送包体的已发布活动 ID，不填分享卡片或落地页的 ID |
| `ScenarioId` | 首次接入 → 场景 | 不限场景时留空。有限制时选中实际场景，复制的代码会自动传入它 |

### 2. 在 Unity 绑定分享按钮

下载 [RippleXA.cs](RippleXA.cs)，放到 `Assets/RippleXA/`。切换构建目标到 Android 或 iOS。核对实际安装包的 `Application.identifier` 与 Console 登记的 Android 包名或 iOS Bundle ID 完全一致。两个平台分别生成脚本，按构建目标使用对应配置，同一工程只保留一个 `InviteButton` 类。

优先使用 Console 生成的脚本。手动接入时，把下方三个大写占位符替换成上表的真实值，按活动填写场景。将脚本保存为 `Assets/InviteButton.cs`。

```csharp
using UnityEngine;

public sealed class InviteButton : MonoBehaviour
{
    void Awake()
    {
        RippleXA.Init(
            "GAME_ID",     // 游戏 ID
            "RIPPLE_ID",   // 当前发送包体的 Ripple ID
            RippleXA.Environment.Production,
            "https://sdk.ripplexa.com");
    }

    public void ShareInvite()
    {
        if (RippleXA.IsBusy) return;
        RippleXA.ShareWithOptions("CONFIG_ID",
            new RippleXA.ShareOptions { ScenarioId = "" },
            result => Debug.Log(result.Error ?? result.Status));
    }
}
```

把脚本挂到首场景中已启用的 GameObject。在分享按钮的 **On Click()** 点 **+**，拖入该对象，选择 **InviteButton → ShareInvite()**。若项目已在其他地方调用 `Init`，只保留一处初始化。不限场景且不需要回调时，按钮方法里只需调用 `RippleXA.Share("CONFIG_ID");`。

### 3. 验证首次真实分享

`Init` 只初始化本地状态。请在真机点击分享，选择测试会话并发送，确认收件人能从新链接打开正确的落地页。编辑器只显示预览框，不能代替真机验收。若没有弹出面板，先看 Unity 日志的错误码，再按 [错误排查](README.md#错误排查) 核对发布版本、发送包体和场景。

收到链接后，按需继续接入 [已安装回流](../../docs/platforms.md) 或 [Google Play 首装](../../docs/play.md)。两台设备如何对照结果见 [真机验收](../../docs/qa.md)。

**可选的离线演示**　没有联网需求时才使用 [Demo](Demo/)。保留 .meta 文件，在空场景中运行 SharePanel.prefab。它自行初始化 Mock，不能与正式脚本同时运行，也不会生成有效邀请。

## 联网配置

| 域名 | 用途 |
|---|---|
| sdk.ripplexa.com | 配置预取、分享创建、归因解析 |
| report.ripplexa.com | 分享结果与 TrackEvent 上报 |
| share.ripplexa.com | 分享链接与落地页 |
| open.ripplexa.com | App Links 和 Universal Links |

自定义 API 源站保留同源上报。正式接入以平台分配的主机名为准，SDK 不会根据外部链接改写带凭证的请求地址。联调时可在 Unity 脚本编译符号中加入 `RIPPLEXA_DIAGNOSTICS`，只输出分享结果的 accepted 或 duplicate 回执状态。这仅表示服务端收到事件，不能证明收件人已读。


接入方在 Console 创建并发布落地页和分享活动，确认发送包、目标包和场景。旧配置改动后需要重新发布。SDK 读取生效版本。请使用 Console 中的实际 ID 替换示例值。

|参数|填写方式|
|---|---|
|`gameId`|游戏 ID，最多 20 个 UTF-8 字节|
|`rippleId`|当前发送或接收包体的 Ripple ID，对应服务端 `ripple_id`。Android 与 iOS 分别配置，最多 20 字节|
|`configId`|已发布的活动配置 ID，最多 20 字节。不要填卡片 ID 或落地页 ID|
|`apiOrigin`|平台确认可用的 HTTPS 源站，不带 API 路径、查询串、片段或凭证。Sandbox 和 Production 均须显式指定|
|`locale`|可选的 BCP 47 语言标签，最长 35 字节。默认读取当前 UI 语言，无法获取时使用 `und`|
|`scenarioId`|仅在活动限定场景时必填，最多 64 字节。必须与已发布的场景列表一致|

快速开始已经使用正式源站。只有在平台另行提供沙箱环境时，才改用 `RippleXA.Environment.Sandbox` 及配套的源站和 ID。

- Editor 联调前切换到 Android 或 iOS 构建目标。`Application.identifier` 必须与后台登记的应用包名一致，`Application.version` 对应应用版本。平台、SDK 版本和安装标识由 Lite 填充。
- 环境枚举不自动选择域名。分别配置测试与生产地址，避免将测试数据写入正式环境。真实请求失败不会降级为 Mock。
- SDK 不需要管理员账号、Console Cookie、API Token、Game Secret 或游戏服务端事件密钥。请勿将它们放入 Unity 项目。

## 场景和预取

需要展示分享文案、验证已发布版本或限定场景时，可用以下两个方法替换 `InviteButton` 内的分享方法，将 `CONFIG_ID` 和 `scn_invite` 换成实际活动和场景 ID。预取是可选步骤。直接分享时使用相同的场景 ID 即可。

```csharp
const string Config = "CONFIG_ID";
const string Scenario = "scn_invite";

void Start()
{
    RippleXA.Prefetch(Config, (preview, error) =>
    {
        if (error != null) { Debug.LogWarning(error); return; }
        Debug.Log(preview.card.title + " / " + preview.config_version);
    }, scenarioId: Scenario);
}

public void ShareInvite()
{
    if (RippleXA.IsBusy) return;
    RippleXA.ShareWithOptions(Config, new RippleXA.ShareOptions
    {
        ScenarioId = Scenario
    }, result => Debug.Log(result.Error ?? result.Status));
}
```

- `Prefetch` 返回卡片、版本字符串、语言和缓存时长。接入方只需处理回调错误。预取不会生成分享链接，也不上传安装 ID。
- 仅缓存最近一组完整请求参数对应的预览，最长 300 秒。需要立即检查新版本时传 `refresh: true`。回调在 Mock 和缓存命中时可能同步执行。示例仅打印诊断信息，实际界面可以根据结果决定是否启用按钮。
- 每次点击都会请求新的分享链接，以创建分享返回的版本为准。可从 `Result` 读取 `ShareId`、`RefCode`、`ConfigVersion`、`CardId`、`Status`、`Error`、`IsMock`。不要把分享回调作为发奖依据。

### 附带邀请参数

在 Console 发布路由名称和允许的参数名后，再把这些字段加入 `ShareOptions`。下例假设允许参数 `room`。

```csharp
var options = new RippleXA.ShareOptions
{
    ScenarioId = "scn_invite",
    UserKey = "player_01",
    RouteArgs = new System.Collections.Generic.Dictionary<string, string>
    {
        { "room", "A12" }
    }
};
RippleXA.ShareWithOptions("CONFIG_ID", options);
```

`UserKey` 可省略，仅传经授权的业务匿名标识，最多 128 字节。路由参数最多 10 对，键和值各限 1–128 个 ASCII 字母、数字、下划线或短横线。不要传联系方式、凭证或任意跳转地址。接收方必须再校验目标和用户权限。

### 系统面板

|平台|交接及回调|
|---|---|
|Android|通过 Intent 交给系统选择器。拉起后为 `unknown`，启动失败为 `failed`|
|iOS|导出 Xcode 时生成 `Libraries/RippleXALite.mm` 并加入 UnityFramework。面板回调为 `dispatched`、`cancelled` 或 `failed`|
|Unity Editor|使用预览框，关闭后为 `unknown`。真实环境下仍可能创建分享和上报事件，离线演示请使用 Mock|

`dispatched` 和 `unknown` 均不能证明收件人打开或分享送达。iOS 桥接源码位于 [RippleXA.cs](RippleXA.cs) 末尾，需要 iOS Build Support 和 Xcode。移除 SDK 后请干净导出，避免残留旧桥接文件。

## 接收归因

首次接入建议先复制 [完整接收组件](../../docs/platforms.md)。下例演示如何把默认 HTTPS 链接接入已有组件，两种写法选一种。

在用户授权且 Init 完成后订阅事件，再启用采集。下面的方法可放入持久化的启动组件，初始化后调用 `EnableInvites()`。将示例域名替换为平台分配的唤起域和分享域，仅传主机名。

```csharp
void EnableInvites()
{
    RippleXA.AttributionReceived += OnInvite;
    RippleXA.EnableAttribution("open.ripplexa.com", "share.ripplexa.com",
        listenForLinks: true,
        readPlay: false);
}

void OnInvite(RippleXA.Attribution a)
{
    if (a.IsMock) return;
    if (a.Status != "matched")
    {
        Debug.LogWarning(a.Source + " " + a.Status + " " + a.Reason);
        return;
    }
    string room;
    if (a.RouteName == "team_invite" && a.RouteArgs != null &&
        a.RouteArgs.TryGetValue("room", out room))
    {
        // 在游戏后端验证房间和权限，验证通过后再进入。
    }
}

void OnDestroy()
{
    RippleXA.AttributionReceived -= OnInvite;
}
```

- 开启链接监听后读取一次冷启动地址并监听热启动事件。默认仅接收已配置 HTTPS 主机上的 `/a/{click_id}` 或 `/s/{ref_code}`，拒绝查询串、片段及额外路径。标识最长 128 位，字符集与路由参数相同。
- 宿主仍需配置 [Android App Links](https://developer.android.com/training/app-links/add-applinks) 和 [iOS Associated Domains](https://developer.apple.com/documentation/xcode/supporting-associated-domains)，并由域名管理方部署匹配包名与签名的关联文件。
- 归因结果包含 `Source`、`Status`、`Reason`。匹配时还可读取 `AttributionId`、`RefCode`、`ConfigId`、`ConfigVersion`、`CardId`、`LandingPageId`、`Channel`、`Conversion`、`RouteName`、`RouteArgs`。直接打开时可能没有落地页或路由。`unmatched` 是有效业务结果，`failed` 表示调用失败，均不可自动发奖。
- Scheme 固定以 `first_open=false` 解析回流。HTTPS 深链的 `first_open` 依据本次启动是否生成安装标识判定。Play 安装来源按安装线索提交。SDK 不会在没有来源时伪造邀请。

### Google Play Install Referrer

[完整首装示例与测试步骤](../../docs/play.md)

主动读取默认关闭。开启 `readPlay` 或调用 `RippleXA.ReadPlayReferrer()` 前，在 Android 宿主的 Gradle dependencies 中加入以下依赖，项目已有时复用。

```gradle
implementation 'com.android.installreferrer:installreferrer:2.2'
```

启用混淆时保留 `-keep class com.android.installreferrer.api.** { *; }`。参考 [Google 接入指南](https://developer.android.com/google/play/installreferrer/library)。Lite 不自动修改 Gradle。缺库会返回 `play_library_unavailable`，不会阻断分享。连接超时为 5 秒。读取或上传失败后可再次主动调用，待上传请求复用原事件 ID。无需每次回到前台都查询。

如果已有自己的采集器，将监听和主动读取都关闭，收到对应来源时分别转交。手动模式不要求 Lite 再添加 Play 依赖。

```csharp
RippleXA.EnableAttribution("open.ripplexa.com", "share.ripplexa.com", false, false);
// 收到 Deep Link 时调用
RippleXA.HandleIncomingLink("https://open.ripplexa.com/a/clk_demo");
// 从 Play 取得安装来源时调用，传内层查询串，不传商店 URL
RippleXA.HandlePlayReferrer("utm_source=game&rx_click_id=clk_demo");
```

自定义唤起需显式指定可信入口，例如 `RippleXA.EnableAttribution("open.ripplexa.com", "share.ripplexa.com", true, false, "mygame://share");`。第五个参数与包体唤起地址去掉查询串后的值逐字一致，包含路径并区分尾部斜杠。仅解析唯一的 `rx_click_id`，忽略业务查询参数。Scheme 回调来源为 `scheme`，按回流处理。

两个 Handle 方法返回是否接收输入。最终归因请看回调。Play 只接受唯一的 `rx_click_id`，不上传原始查询串。安装 ID、Play 处理状态和待上传请求保存在 PlayerPrefs。请评估系统备份恢复、数据授权与本地存储策略。归因事件凭证仅保存在进程内。

## 业务事件

真实归因匹配后，在实际业务动作发生时调用。支持 `identify`、`register`、`tutorial`。退出或切换账号时调用 `RippleXA.ClearAttribution()`，清除当前归因身份和凭证。该调用不重置安装标识，也不会撤回已发给服务端的事件。

```csharp
RippleXA.TrackEvent("register", "player_01", error =>
{
    if (error != null) Debug.LogWarning(error);
});
```

成功接收或确认重复时 error 为 null。服务端拒绝当前事件时返回具体错误码。请勿把 HTTP 200 当成全部事件已入账。支付确认和退款由游戏后端处理。

|触发点|对应请求|次数|
|---|---|---|
|Init|本地初始化|0|
|可选预取|POST `/v1/configs/resolve`|0 或 1|
|真实分享|POST `/v1/shares`|每次点击 1 次|
|系统面板返回后|POST `/v1/events`，分享结果|尝试 1 次异步上报|
|有效链接或安装线索|POST `/v1/attributions/resolve`|每条接受的线索通常 1 次|
|归因后的业务事件|POST `/v1/events`，业务事件|每次调用通常 1 次|

## 错误排查

先定位最后一个成功步骤。如果活动刚刚更新，请重新发布并创建一条新分享。旧链接对应原发布版本。测试时先在同平台验证，再换另一平台接收。

### 1. 配置验证按钮不可用或预取失败

在 Console 的「首次接入」依次选游戏、发送包体、活动和场景。游戏须启用，主落地页和活动须发布。核对最终 APK 或 iOS 主应用的标识，尤其注意 CI、渠道脚本和构建变体。Android 和 iOS 即使同名也要分别用自己的 Ripple ID。

在移动平台构建目标下，初始化后调用下面的方法。configId 使用活动 ID，未限定场景时 scenarioId 传空字符串。它只刷新预取，不创建分享。

```csharp
public static void CheckInvite(string configId, string scenarioId)
{
    RippleXA.Prefetch(configId, (p, error) => {
        if (error != null || p == null) {
            UnityEngine.Debug.LogWarning("Preview failed " + (error ?? "empty"));
            return;
        }
        UnityEngine.Debug.Log("Preview " + p.config_version);
    }, scenarioId: scenarioId, refresh: true);
}
```

返回 mock 时检查初始化环境。控制台和客户端应返回相同的发布版本。Console 成功而手机失败时，先核对两者使用的部署环境、设备 DNS、HTTPS 证书和网络，再检查最终包名。专属环境须确认 Console 预取代理和 SDK API 指向同一后端，自定义源站还须接收同源事件。不要向客户端提供 Game Secret。

### 2. 面板没出现、收件人没看到卡片

- 查看 Result 的 IsMock、Error、Status 和 ConfigVersion。ShareId 在发请求前生成，单有它不能证明服务端已创建邀请。`invalid_share` 时确认返回的配置、分享地址和有效期，核对手机时间。
- iOS 检查 UnityFramework 是否编译了 RippleXALite.mm，回到应用前台，等待已有弹窗关闭。Android 检查当前 Activity。等前一次回调结束再点。
- iOS 的 cancelled 是取消，dispatched 表示系统活动完成。Android 的 unknown 不能判定送达。需要在接收端实际检查新消息。若只有链接，先验证无需登录即可获取分享页 HTML、OG 标题、描述和图片，确认图片直连有效。用新邀请排除预览缓存。

### 3. 页面缺按钮、商店错误或打不开游戏

- 只在跨平台时缺按钮，先看活动的目标包体。每条支持双端接收的活动均需指定同一游戏的 Android 和 iOS 目标包，或让服务端可唯一确定各平台的包。分别核对 Android 包名和 iOS 数字 App ID，发布后从新链接重测。
- 查看打开按钮的协议、主机、路径是否与游戏允许列表、包体唤起地址、系统注册和 EnableAttribution 的 openEndpoint 一致。可信入口不带查询串，实际 Scheme 唤起须携带唯一的 `rx_click_id`。应用内浏览器拦截时，用系统浏览器打开原分享页并主动点按钮。
- 系统也打不开时，检查 Android 已打包的 Manifest 或 iOS 主应用 URL Types。分别在应用退出和后台运行时测试。能唤起只说明系统可路由，还要继续核对归因。

### 4. 已打开游戏，仍无匹配或无回调

先订阅 AttributionReceived，再调用 EnableAttribution。自动监听和手动转交选一种。手动转交保留完整 URL，HandleIncomingLink 返回 true 只代表受理。检查冷启动入口、热启动事件及其他插件是否截断参数。回调按 Source、Status、Reason 和 Conversion 判断。

| 结果 | 下一步 |
|---|---|
| `unknown_code` / `expired` | 核对是否跨环境或使用了旧邀请，从已发布活动重新分享，不手造参数 |
| `package_mismatch` | 接收方用自己的 Ripple ID 初始化，核对目标游戏、平台、包体和安装版本 |
| `already_attributed` | 先核对这次安装已有的匹配，重复打开不计作新增。用独立测试实例复测 |
| `play_library_unavailable` / `service_unavailable` / `timeout` | 检查最终包的 Play 依赖、混淆保留、商店服务和设备联网，参阅平台配置 |
| `no_referrer` | 从新分享页点下载，用有资格的账号通过 Google Play 安装后首次打开。侧载、直接搜索商店和已安装状态不能验证该路径 |
| `matched` | 核对活动版本和邀请摘要。回流看 reflow_open，Play 安装看 install_open。iOS 商店安装后可引导用户重新点击原邀请 |

### 5. 已匹配但业务事件没有确认

检查注册或教程是否真实发生、是否切换账号或已清除归因。查看 TrackEvent 的逐项回调，不能只看 HTTP 200。仅允许测试构建启用 RIPPLEXA_DIAGNOSTICS 观察 share_result 的 accepted 或 duplicate。未取得可信业务校验前不要自动发奖。

### 6. 联系支持

记录带时区的时间、发送和接收平台、应用与 SDK 版本、Config ID、发布版本、场景、最后成功步骤、错误码及可见的请求 ID。通过双方约定的私密支持渠道提供必要的 ShareId 或 Click ID，或先提供摘要。请勿粘贴完整邀请链接、Referrer、用户标识、Cookie、密钥和原始日志。录屏时移除联系人和通知。

### 常见错误码

|错误或现象|检查方法|
|---|---|
|`select_mobile_target`|在 Unity 切换到 Android 或 iOS 构建目标|
|`invalid_config`、`invalid_options`|检查 ID、场景、参数个数、字符和长度。服务端仍会校验白名单|
|`NOT_ALLOWED`|核对发送包体、场景及已发布版本|
|`system_share_disabled`|旧活动与 Lite 不兼容。在 Console 复制活动，核对内容并发布，客户端改用新的 Config ID 后重新预取|
|`CONFIG_NOT_RELEASED`|先发布落地页，再发布活动配置。强制刷新预览核对版本|
|`invalid_preview`、`invalid_response`|检查代理有无返回 HTML、是否连到正确 API、SDK 和服务端响应字段是否匹配|
|`busy`、`panel_unavailable`|避免重复点击。检查当前 Activity 或 iOS 展示控制器和桥接文件|
|`network_error`、`http_…`|检查 HTTPS 主机名、证书、网络和网关。不要关闭 TLS 校验|
|`attribution_required`、`invalid_event`|确认本次会话已有真实匹配、凭证未清除，事件名和用户标识有效|
|`INVALID_EVENT`、`SCOPE_MISMATCH`、`IDEMPOTENCY_CONFLICT`|服务端逐项拒绝。检查事件字段、归因范围和重复事件内容，避免盲目重发|
|`event_rejected`|响应未确认本次事件或拒绝信息异常。保留脱敏信息联系技术支持|

## 已知限制

> [!CAUTION]
> **重试策略**　分享结果与业务事件不会持久化重试。失败的分享结果只记录警告。Play 安装来源有独立的暂存和恢复逻辑。
>
> **数据范围**　Lite 不自动上报无来源会话、全量活跃或 SDK 调用指标，也不提供客户端支付结算。
>
> **分享内容**　目前发送文本和链接。预览中的 image_url 不会作为二进制图片附件发送。未集成第三方社交平台 SDK。
>
> Android 系统面板无法确认最终发送结果。iOS 经 App Store 安装后没有可用的邀请线索时，Lite 无法恢复原始邀请。

## 验证记录

按源码使用的 [UnityWebRequest.result](https://docs.unity3d.com/2020.1/Documentation/ScriptReference/Networking.UnityWebRequest-result.html) 等 API 推算，最低版本为 Unity 2020.1。建议使用 Unity 2021.3 LTS 或更高版本进行项目验证。

0.2.3 在 Unity 6000.7.1f1 的 Android 和 iOS 目标各通过 24 项 Editor 检查和 HTTPS 配置预取。

| 检查项 | 结果 |
|---|---|
| Android | ARM64 IL2CPP 构建、签名及安装通过。在 Android 11 真机验证系统面板、Telegram 测试消息和原始链接打开 |
| iOS | iPhone 真机签名安装、正式预取、系统分享取消回调和 Scheme 冷热启动匹配通过。测试通过 Xcode 传入真实页面 URL，外部浏览器点击须单独验证 |
| 分享预览 | Telegram 测试群显示标题、描述和图片缩略图 |
| 回流与安装 | Android 真机通过 Telegram 热启动和 Chrome 冷启动的 Scheme 回流验证。Google Play 内部测试安装取得真实 Referrer，三次均匹配各自分享。HTTPS 应用关联需按厂商域名另测 |

Unity 最低版本、正式签名和混淆、iPad 弹窗、断网重启、冷热启动、商店回退和真实安装归因仍需按应用配置验收。
