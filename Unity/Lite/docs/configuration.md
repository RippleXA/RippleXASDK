# 联网配置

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
