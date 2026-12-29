# 验证记录

按源码使用的 [UnityWebRequest.result](https://docs.unity3d.com/2020.1/Documentation/ScriptReference/Networking.UnityWebRequest-result.html) 等 API 推算，最低版本为 Unity 2020.1。建议使用 Unity 2021.3 LTS 或更高版本进行项目验证。

0.2.3 在 Unity 6000.7.1f1 的 Android 和 iOS 目标各通过 24 项 Editor 检查和 HTTPS 配置预取。

| 检查项 | 结果 |
|---|---|
| Android | ARM64 IL2CPP 构建、签名及安装通过。在 Android 11 真机验证系统面板、Telegram 测试消息和原始链接打开 |
| iOS | iPhone 真机签名安装、正式预取、系统分享取消回调和 Scheme 冷热启动匹配通过。测试通过 Xcode 传入真实页面 URL，外部浏览器点击须单独验证 |
| 分享预览 | Telegram 测试群显示标题、描述和图片缩略图 |
| 回流与安装 | Android 真机通过 Telegram 热启动和 Chrome 冷启动的 Scheme 回流验证。Google Play 内部测试安装取得真实 Referrer，三次均匹配各自分享。HTTPS 应用关联需按厂商域名另测 |

Unity 最低版本、正式签名和混淆、iPad 弹窗、断网重启、冷热启动、商店回退和真实安装归因仍需按应用配置验收。
