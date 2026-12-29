# 接收归因

首次接入建议先复制 [完整接收组件](deep-links.md)。下例演示如何把默认 HTTPS 链接接入已有组件，两种写法选一种。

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

## Google Play Install Referrer

[完整首装示例与测试步骤](play-referrer.md)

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
