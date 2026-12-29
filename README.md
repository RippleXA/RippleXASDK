# RippleXA SDK

[SDK 使用许可](LICENSE.md) · [数据与隐私](docs/privacy.md)

供 RippleXA 客户和受托开发者集成、修改并随游戏商用分发。禁止单独转售或分发 SDK。

[开发者文档](docs/index.md) · [AI 接入指引](AGENTS.md)

将分享链接和邀请归因接入 Unity 游戏。当前提供 **Unity Lite 0.2.4 预览版**，支持 Android 和 iOS 构建目标。

[接入指南](Unity/Lite/README.md) · [单文件源码](Unity/Lite/RippleXA.cs) · [离线 Demo](Unity/Lite/Demo/) · [更新记录](CHANGELOG.md)

> [!IMPORTANT]
> 从 0.2.1 升级时替换 RippleXA.cs 即可，原有初始化参数不变。正式 API 使用 `https://sdk.ripplexa.com`，客户端事件自动发送到 `https://report.ripplexa.com`。请放通两个 HTTPS 域名。
>
> HTTPS 唤起需要域名关联，Scheme 需要系统注册和可信入口。请在真机核对归因回调。

## 快速开始

还没有活动？先看[从创建游戏到发布活动](https://console.ripplexa.com/#/docs?topic=integration)。已能分享？继续验证 [已安装回流](docs/platforms.md)、[Google Play 首装](docs/play.md) 或 [双机验收](docs/qa.md)。

1. 在 [Console 首次接入](https://console.ripplexa.com/#/dev/quickstart) 选择已启用游戏的 Game ID、当前发送包体的 Ripple ID 和已发布活动的 Config ID。若活动限制场景，请选中场景。点击「验证配置」后核对版本和标题。
2. 将 [RippleXA.cs](Unity/Lite/RippleXA.cs) 放入 Unity 的 `Assets` 运行时目录。复制 Console 生成的正式环境代码，保存为 `Assets/InviteButton.cs`。专属部署使用自己的 Console。
3. 把脚本挂到启动对象，绑定按钮的 On Click() 到 `InviteButton.ShareInvite`。在真机发给测试收件人，确认链接能打开落地页。

[查看参数来源、完整脚本和验收步骤](Unity/Lite/README.md#快速开始)。可选 Demo 只用于离线演示，无需导入。

## 选择接入方式

|需要的能力|Lite 的接入方式|
|---|---|
|文本和链接分享|单个 C# 文件。Android 调用系统 Intent，iOS 导出时生成可审查的 Objective-C++ 桥接源码|
|提前展示卡片或使用受限场景|[Prefetch 与 ShareWithOptions](Unity/Lite/README.md#场景和预取)|
|Deep Link 和 Google Play 安装来源|[自动监听或手动转交](Unity/Lite/README.md#接收归因)。主动读取 Play 来源需要宿主添加 Google 官方依赖|
|登录绑定、注册、新手教程|[归因后的业务事件](Unity/Lite/README.md#业务事件)|

## 使用前请确认

| 能力 | 适用范围 |
|---|---|
| Android | 已在真机验证 Telegram 分享、Scheme 回流和 Google Play 首装归因 |
| iOS | iPhone 已验证签名安装、预取、系统分享取消和 Scheme 冷热启动归因 |
| 分享 | 系统面板发送文本和链接，预览图片由接收平台抓取 |
| 数据 | 采集分享归因及显式上报的业务事件。业务事件失败后由宿主决定是否重试 |

[Console 接入流程](https://console.ripplexa.com/#/docs) · [平台验证记录](Unity/Lite/README.md#验证记录)

联网前，请确认活动已发布，并为受限活动传入正确的场景 ID。请勿把 Console 密码、API Token、Game Secret 或服务端事件密钥放入游戏。
