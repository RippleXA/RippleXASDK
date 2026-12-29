# RippleXA SDK

[SDK 使用许可](LICENSE.md) · [数据与隐私](docs/privacy.md)

供 RippleXA 客户和受托开发者集成、修改并随游戏商用分发。禁止单独转售或分发 SDK。

[开发者文档](docs/index.md) · [AI 接入指引](AGENTS.md)

将分享链接和邀请归因接入 Unity 游戏。当前提供 **Unity Lite 0.2.3 预览版**，支持 Android 和 iOS 构建目标。

[接入指南](Unity/Lite/README.md) · [单文件源码](Unity/Lite/RippleXA.cs) · [可选 Demo](Unity/Lite/Demo/) · [更新记录](CHANGELOG.md)

> [!IMPORTANT]
> 从 0.2.1 升级时替换 RippleXA.cs 即可，原有初始化参数不变。正式 API 使用 `https://sdk.ripplexa.com`，客户端事件自动发送到 `https://report.ripplexa.com`。请放通两个 HTTPS 域名。
>
> HTTPS 唤起需要域名关联，Scheme 需要系统注册和可信入口。请在真机核对归因回调。

## 从 Mock 开始

1. 将 [RippleXA.cs](Unity/Lite/RippleXA.cs) 复制到项目的 `Assets` 运行时目录，避开 `Editor`。
2. 在启动脚本的 `Awake` 中调用一次 `RippleXA.Init("g_demo", "p_demo", RippleXA.Environment.Mock);`。
3. 在分享按钮的点击回调中调用 `RippleXA.Share("cfg_invite");`。

也可以单独导入 [Demo](Unity/Lite/Demo/)，保留 .meta 文件，将 SharePanel.prefab 拖入空场景。Demo 自带初始化，不要同时运行两套启动代码。Editor 弹出预览框，移动设备可打开真实系统面板，分享内容使用示例链接。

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

联网前，请确认配置已发布、允许 `system`，并为受限活动传入正确的场景 ID。请勿把 Console 密码、API Token、Game Secret 或服务端事件密钥放入游戏。
