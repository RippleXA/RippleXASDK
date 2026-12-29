# RippleXA Unity Lite 0.2.4 接入指南

[返回 SDK 首页](../../README.md) · [下载源码](RippleXA.cs) · [离线示例](Demo/) · [更新记录](CHANGELOG.md)

Lite 将分享文案和链接交给 Android 或 iOS 系统面板，并在接收方打开游戏后解析邀请来源。复制一个 C# 文件即可接入核心功能。示例 Prefab、Play 来源读取与业务事件可按需选用。

**Unity Lite 内测**　受邀内测团队及其指定开发者可在约定项目内集成、修改和内部测试。正式生产使用及商业发行须另获授权。详见 [使用许可](LICENSE.md)。

> [!IMPORTANT]
> 从 0.2.1 升级时替换 RippleXA.cs 即可，原有初始化参数不变。正式 API 使用 `https://sdk.ripplexa.com`，客户端事件自动发送到 `https://report.ripplexa.com`。请放通两个 HTTPS 域名。
>
> HTTPS 唤起需要域名关联，Scheme 需要系统注册和可信入口。请在真机核对归因回调。


[开发者指南](docs/index.md) · [API 参考](docs/api.md) · [AI 接入指引](AGENTS.md) · [数据与隐私](docs/privacy.md) · [使用许可](LICENSE.md)

## 快速开始

[取得三个 ID，绑定按钮并发送第一条邀请](docs/quickstart.md)

## 联网配置

[配置 SDK 源站、语言和包体](docs/configuration.md)

## 场景和预取

[验证活动、指定场景并传递邀请参数](docs/sharing.md)

## 接收归因

[订阅归因回调并处理邀请](docs/attribution.md)

## 业务事件

[上报登录、注册和教程事件](docs/events.md)

## 错误排查

[根据错误码定位接入问题](docs/troubleshooting.md)

## 已知限制

[查看 Unity 兼容性和平台限制](docs/limitations.md)

## 验证记录

[查看已验证的版本与测试范围](docs/validation.md)

## Google Play Install Referrer

[已安装回流](docs/deep-links.md) · [Google Play 首装](docs/play-referrer.md) · [双机验收](docs/testing.md)
