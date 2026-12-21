# RippleXA Unity Lite · 0.1.0 开发预览

面向 Android 和 iOS 游戏。按当前源码使用的 API 推算，最低版本为 **Unity 2020.1**，建议从 Unity 2021.3 LTS 或更高版本开始集成。

- 网络请求使用 [UnityWebRequest.result](https://docs.unity3d.com/2020.1/Documentation/ScriptReference/Networking.UnityWebRequest-result.html)。[2019.4 的实现](https://github.com/Unity-Technologies/UnityCsReference/blob/2019.4/Modules/UnityWebRequest/Public/UnityWebRequest.bindings.cs) 缺少该属性，当前源码不能直接编译。
- Unity 2020.1 已提供 [Deep Link 事件](https://docs.unity3d.com/2020.1/Documentation/ScriptReference/Application-deepLinkActivated.html) 和 [iOS 工程导出接口](https://docs.unity3d.com/2020.1/Documentation/ScriptReference/iOS.Xcode.PBXProject.html)。
- 兼容性检查使用 C# 7.3 编译源码和 Demo，覆盖 Android、iOS、Editor 及两种移动平台的 Editor 分支。使用模拟 Unity API，尚未通过真实 Unity Editor、IL2CPP、Xcode 或设备验证。

只将 RippleXA.cs 放入 Assets 下的普通运行时代码目录。无需导入 Demo。所有公开方法在 Unity 主线程调用。

## 1. 手动初始化

在游戏启动脚本的 Awake 中执行一次。初始化读取或生成本地安装 ID，不访问网络。相同参数可重复调用，切换配置需重新启动游戏。

```csharp
RippleXA.Init("g_demo", "p_demo", RippleXA.Environment.Mock);
```

按 SHARE-SDK.md v1 第 3 节，gameId 对应 games.id，rippleId 对应 packages.id。bundle_id 自动取 Application.identifier。不要填写管理员凭据或游戏密钥。

Sandbox 和 Production 需要第四个参数 apiOrigin（由厂商配置的可信 HTTPS 源站，不含路径）。真实域名待后端确定，请分环境传入，避免共用。第五个参数 locale 可显式指定游戏语言，例如 zh-CN。Editor 联调时先选择 Android 或 iOS 构建目标。

## 2. 分享按钮

```csharp
RippleXA.Share("cfg_invite");
```

需要结果时可传第二个参数，例如 `RippleXA.Share("cfg_invite", r => Debug.Log(r.Error ?? r.Status));`。Mock 使用保留域名，链接不能完成真实跳转。Editor 预览文案和 URL，手机请求系统文本与链接分享。Android 只知道是否提交面板，结果为 unknown。iOS 根据面板回调给出 dispatched、cancelled 或 failed。所有状态都不能证明收件人收到分享。

iOS 导出会生成 Libraries/RippleXALite.mm 并加入 UnityFramework。源码在 RippleXA.cs 末尾，使用 Unity iOS Build Support 和 Xcode 编译。移除 SDK 后请重新干净导出。

## 3. 接收归因

在用户同意后、完成 Init 的启动场景中注册一次。以下域名仅用于示例，正式环境应使用自己配置的域名。

```csharp
RippleXA.AttributionReceived += OnAttribution;
RippleXA.EnableAttribution("open.example.com", "share.example.com",
    listenForLinks: true, readPlay: Application.platform == RuntimePlatform.Android);
```

```csharp
void OnAttribution(RippleXA.Attribution a)
{
    if (a.IsMock || a.Status != "matched") return;
    // 仅按游戏白名单处理 a.RouteName，奖励另由游戏后端确认。
}
void OnDestroy() { RippleXA.AttributionReceived -= OnAttribution; }
```

- Deep Link 读取 Application.absoluteURL 并监听 Application.deepLinkActivated。只接受精确 HTTPS 主机和 /a/{click_id}、/s/{ref_code}，暂限字母、数字、下划线、短横线，最长 256 字符。拒绝查询串、片段及额外路径，连续相同链接两秒内去重。
- 仍需宿主配置 [Android App Links](https://developer.android.com/training/app-links/add-applinks) 和 [iOS Associated Domains](https://developer.apple.com/documentation/xcode/supporting-associated-domains)，并部署对应域名关联文件。可按 [Unity 链接事件说明](https://docs.unity3d.com/ScriptReference/Application-deepLinkActivated.html) 检查冷、热启动。
- 主动读取 Play 来源需在 Android 宿主 Gradle dependencies 内加入 `implementation 'com.android.installreferrer:installreferrer:2.2'`，已有依赖时复用。在开启混淆的工程加入 `-keep class com.android.installreferrer.api.** { *; }`。参考 [Google 官方接入指南](https://developer.android.com/google/play/installreferrer/library)。SDK 不自动改写 Gradle。缺库会回调失败，不阻塞分享。
- readPlay 默认关闭。也可在首次运行时手动调用 RippleXA.ReadPlayReferrer()。连接超时 5 秒，不阻塞游戏。成功读取后记录完成状态或待上传请求。失败后下次主动调用或重新启用 readPlay 会重试，待上传请求复用 event_id。不要在每次切回前台时重新查询。
- 若游戏已有采集器，使用下面的手动模式。传入 Play 返回的内层查询串，不传商店 URL。手动模式无需新增 Play 依赖。方法返回值表示本次输入是否被接收，归因结果由事件返回。

```csharp
RippleXA.EnableAttribution("open.example.com", "share.example.com", false, false);
RippleXA.HandleIncomingLink("https://open.example.com/a/clk_demo");
RippleXA.HandlePlayReferrer("utm_source=game&rx_click_id=clk_demo");
```

Mock 仅返回 mock / captured，不模拟归因成功，也不查询真实商店。Play 只提取唯一 rx_click_id，不上传原始字符串。安装 ID、Play 完成状态和待上报内容存于 PlayerPrefs，接入方需评估系统备份跨安装恢复的影响。

## 4. 联调边界

查找源码内 CONTRACT-DRAFT 和 MOCK-ONLY。当前以 WebConsole 仓库 docs/SHARE-SDK.md 和 docs/share-sdk.openapi.json 为草案。

|触发|草案接口|现状|
|---|---|---|
|点击分享|POST /v1/shares|直接请求 system 渠道，无预取。校验配置、分享 ID、渠道、HTTPS 链接与过期时间|
|分享结果|POST /v1/events|短期 event_token 仅用于 Bearer 请求头。异步尝试一次，核对 accepted / duplicate|
|收到有效链接或 Play 来源|POST /v1/attributions/resolve|只返回归因 ID、状态、来源、原因、分享码和路由名等摘要，不执行跳转|

待定项包括正式域名、错误码、路由参数、渠道限制、可选时间戳缺失时的处理（当前为 0）、归因凭证的后续用途和重试策略。当前 first_open 根据安装标识是否首次生成判定，Play 安装来源按草案固定 true。未接入配置预取、图片、自定义业务参数、业务事件、分享结果持久重试和完整归因路由。真实请求失败不会退回 Mock。

## 5. 验收

导入 Demo 整个目录并保留 .meta，将 SharePanel.prefab 拖入空场景。Play 模式分别点击 Share invite、Deep Link、Referrer。面板应预览示例文案，后两个按钮显示对应来源及 mock。Demo 使用独立场景，避免和游戏初始化冲突。

真机待测项包括 Android 文本接收、缺少 Play 库时的降级、Google Play 内测安装后读取一次来源、断网重启重传、iPhone 取消与分享、iPad 弹窗位置、重复导出 Xcode、两端冷启动和热启动、外域拒绝及 release 混淆。真实后端可用后检查分享与上报各一次、空启动零请求、每条有效归因线索一次解析。
