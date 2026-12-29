# 错误排查

先定位最后一个成功步骤。如果活动刚刚更新，请重新发布并创建一条新分享。旧链接对应原发布版本。测试时先在同平台验证，再换另一平台接收。

## 1. 配置验证按钮不可用或预取失败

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

## 2. 面板没出现、收件人没看到卡片

- 查看 Result 的 IsMock、Error、Status 和 ConfigVersion。ShareId 在发请求前生成，单有它不能证明服务端已创建邀请。`invalid_share` 时确认返回的配置、分享地址和有效期，核对手机时间。
- iOS 检查 UnityFramework 是否编译了 RippleXALite.mm，回到应用前台，等待已有弹窗关闭。Android 检查当前 Activity。等前一次回调结束再点。
- iOS 的 cancelled 是取消，dispatched 表示系统活动完成。Android 的 unknown 不能判定送达。需要在接收端实际检查新消息。若只有链接，先验证无需登录即可获取分享页 HTML、OG 标题、描述和图片，确认图片直连有效。用新邀请排除预览缓存。

## 3. 页面缺按钮、商店错误或打不开游戏

- 只在跨平台时缺按钮，先看活动的目标包体。每条支持双端接收的活动均需指定同一游戏的 Android 和 iOS 目标包，或让服务端可唯一确定各平台的包。分别核对 Android 包名和 iOS 数字 App ID，发布后从新链接重测。
- 查看打开按钮的协议、主机、路径是否与游戏允许列表、包体唤起地址、系统注册和 EnableAttribution 的 openEndpoint 一致。可信入口不带查询串，实际 Scheme 唤起须携带唯一的 `rx_click_id`。应用内浏览器拦截时，用系统浏览器打开原分享页并主动点按钮。
- 系统也打不开时，检查 Android 已打包的 Manifest 或 iOS 主应用 URL Types。分别在应用退出和后台运行时测试。能唤起只说明系统可路由，还要继续核对归因。

## 4. 已打开游戏，仍无匹配或无回调

先订阅 AttributionReceived，再调用 EnableAttribution。自动监听和手动转交选一种。手动转交保留完整 URL，HandleIncomingLink 返回 true 只代表受理。检查冷启动入口、热启动事件及其他插件是否截断参数。回调按 Source、Status、Reason 和 Conversion 判断。

| 结果 | 下一步 |
|---|---|
| `unknown_code` / `expired` | 核对是否跨环境或使用了旧邀请，从已发布活动重新分享，不手造参数 |
| `package_mismatch` | 接收方用自己的 Ripple ID 初始化，核对目标游戏、平台、包体和安装版本 |
| `already_attributed` | 先核对这次安装已有的匹配，重复打开不计作新增。用独立测试实例复测 |
| `play_library_unavailable` / `service_unavailable` / `timeout` | 检查最终包的 Play 依赖、混淆保留、商店服务和设备联网，参阅平台配置 |
| `no_referrer` | 从新分享页点下载，用有资格的账号通过 Google Play 安装后首次打开。侧载、直接搜索商店和已安装状态不能验证该路径 |
| `matched` | 核对活动版本和邀请摘要。回流看 reflow_open，Play 安装看 install_open。iOS 商店安装后可引导用户重新点击原邀请 |

## 5. 已匹配但业务事件没有确认

检查注册或教程是否真实发生、是否切换账号或已清除归因。查看 TrackEvent 的逐项回调，不能只看 HTTP 200。仅允许测试构建启用 RIPPLEXA_DIAGNOSTICS 观察 share_result 的 accepted 或 duplicate。未取得可信业务校验前不要自动发奖。

## 6. 联系支持

请在发放账号或内测邀请的原沟通渠道联系 RippleXA 项目对接人，由对接人协助安排技术支持。

记录带时区的时间、发送和接收平台、应用与 SDK 版本、Config ID、发布版本、场景、最后成功步骤、错误码及可见的请求 ID。通过双方约定的私密支持渠道提供必要的 ShareId 或 Click ID，或先提供摘要。请勿粘贴完整邀请链接、Referrer、用户标识、Cookie、密钥和原始日志。录屏时移除联系人和通知。

## 常见错误码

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
