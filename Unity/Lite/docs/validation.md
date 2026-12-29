# 验证记录

## Unity Lite 0.2.4

| 验证环境 | Editor 检查 | HTTPS 配置预取 | 安装包构建与真机回归 |
|---|---|---|---|
| Unity 6000.7.1f1 · Android 目标 | 24/24 通过 | 通过 | 本轮未执行 |
| Unity 6000.7.1f1 · iOS 目标 | 24/24 通过 | 通过 | 本轮未执行 |

两次检查使用与公开下载相同的 RippleXA.cs。检查覆盖初始化、预取、链接解析、重复回调处理和模拟分享等。HTTPS 预取验证了已发布活动的正常返回，未单独验证旧活动触发 `system_share_disabled` 的分支。

## Unity 版本兼容性

| Unity 编辑器 | 结论 | 接入建议 |
|---|---|---|
| 6000.7.1f1 | 本版已验证 | 复现上述检查时推荐使用此版本 |
| 2021.3 LTS 及以上的其他版本 | 满足已检查的 API 要求，未逐版实测 | 推荐用项目当前维护的版本做双端构建和真机验收 |
| 2020.1 至 2021.2 | 2020.1 是当前源码的 API 下限，该范围未实测 | 在项目分支先编译，再验证网络请求和平台导出 |
| 2019.4 及更早版本 | 当前源码不能直接编译 | 升级编辑器后再接入 |

网络请求直接读取 [UnityWebRequest.result](https://docs.unity3d.com/2020.1/Documentation/ScriptReference/Networking.UnityWebRequest-result.html) 并比较 `UnityWebRequest.Result.Success`。[Unity 2019.4](https://docs.unity3d.com/2019.4/Documentation/ScriptReference/Networking.UnityWebRequest.html) 使用 `isNetworkError` 和 `isHttpError`，缺少上述成员。还需使用 [Deep Link 事件](https://docs.unity3d.com/2020.1/Documentation/ScriptReference/Application-deepLinkActivated.html) 和 [iOS 工程导出接口](https://docs.unity3d.com/2020.1/Documentation/ScriptReference/iOS.Xcode.PBXProject.html)。API 下限仅用于评估源码兼容性，不能保证具体项目打包、签名或上架成功。

## 历史真机验证

以下结果来自早期测试包，不计入 0.2.4 的真机覆盖。

| 版本 | 已验证的操作 | 适用范围 |
|---|---|---|
| 0.2.3 · Android | Scheme 热启动和冷启动回流，Google Play 内部测试安装后读取 Referrer，三次匹配各自分享 | 测试应用和对应商店轨道 |
| 0.2.3 · iOS | iPhone 签名安装、正式预取、系统分享取消回调、Scheme 冷热启动匹配 | 通过 Xcode 传入真实页面 URL，外部浏览器点击需另测 |
| 早期 Android 测试包 | ARM64 IL2CPP 构建与安装，Telegram 发送、卡片标题、描述、缩略图及链接打开 | Android 11 测试设备和测试会话 |

发布前请按 [真机验收与日志](testing.md) 使用自己的包名、签名、域名和商店渠道测试，分别检查冷启动、热启动、未安装时的商店去向和实际归因结果。
