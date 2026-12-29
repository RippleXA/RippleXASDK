# Unity Lite 更新记录

## Unity Lite 0.2.4

### 运行时与示例

- 默认预取检查活动是否支持系统分享。旧活动不兼容时返回 `system_share_disabled`，处理方法见 [错误排查](docs/troubleshooting.md)。显式传入渠道的诊断预取仍按指定渠道执行。
- 简化示例面板的分享调用。分享方式和请求次数保持不变。

### 发布后文档修订

- 快速开始改用正式环境，说明游戏、发送包体、活动和场景的取值位置。
- 补充回流、Google Play 首装和双机验收示例，区分 [本版检查和历史真机记录](docs/validation.md)。
- 明确 [受邀内测团队的使用范围](LICENSE.md)。以上修订沿用 0.2.4 运行时。

## Unity Lite 0.2.3

### 运行时

- 支持显式指定可信 Scheme 或 HTTPS 回流入口，校验唯一点击标识，区分 Scheme 回流与 Play 安装。原有 HTTPS 调用保持可用。

### 发布后文档修订

- 明确 [使用许可](LICENSE.md)、[数据与隐私](docs/privacy.md)，补充 [排查步骤](docs/troubleshooting.md) 和 iPhone 真机验证范围。

## Unity Lite 0.2.2

- 适配平台四域名部署。分享结果和归因后业务事件发往 report.ripplexa.com。配置预取、创建分享和解析归因继续使用 sdk.ripplexa.com。
- 初始化签名保持兼容，自定义 API 源站仍同源上报。可选编译符号 RIPPLEXA_DIAGNOSTICS 用于核验分享事件回执，不记录令牌或用户标识。

## Unity Lite 0.2.1

- `TrackEvent` 识别服务端同一批次中针对当前事件的拒绝码，例如 `INVALID_EVENT` 和 `SCOPE_MISMATCH`。收到 HTTP 200 仍需检查逐项回执。
- 异步 `share_result` 上报失败时记录错误码，不输出事件凭证。分享结果回调仍只描述系统面板交接。
- 预取请求并发完成时，旧响应不再覆盖更新的缓存。分享校验失败后，在途的旧预取不能恢复已失效缓存。
- 初始化时对语言参数执行首尾空白和 35 字节上限检查。使用 BCP 47 语言标签。
- 可选示例加入预取、`system` 检查和场景参数，在 Mock 模式下可直接操作。

## Unity Lite 0.2.0 · API v1 适配

- 新增 `Prefetch`、`ShareWithOptions`、`TrackEvent` 和 `ClearAttribution`，保留原有 `Share(configId)`。
- 支持场景、匿名用户标识、业务路由参数、字符串配置版本和归因目标信息。游戏、包体和配置 ID 各限 20 个 UTF-8 字节。
- 归因凭证留在进程内。调用 ClearAttribution 后忽略退出前尚未完成的归因解析响应。

## Unity Lite 0.1.0 · 初版

手动初始化、系统分享、深链解析、Google Play 安装来源采集及可选分享面板示例。

## 从旧版升级

替换项目中原有的 `RippleXA.cs`，保留 Unity 的 .meta，避免重复定义类。使用示例的项目可同步替换 Demo 脚本。核对游戏 ID、包体 Ripple ID、包名和场景授权。iOS 建议重新导出干净的 Xcode 工程。
