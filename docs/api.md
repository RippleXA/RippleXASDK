# API 与回调

所有方法通过静态类 `RippleXA` 在 Unity 主线程调用。见 [联网配置](../Unity/Lite/README.md#联网配置) 的参数表。不要将 Console 凭据放入游戏。

## 初始化与配置

|调用|输入与返回|
|---|---|
|`Init(gameId, rippleId, environment, apiOrigin = null, locale = null)`|手动初始化。Mock 可省略源站。Sandbox 和 Production 要求显式 HTTPS 地址。初始化后用 IsInitialized 检查状态|
|`Prefetch(configId, done, scenarioId = "", channel = "", refresh = false)`|done 接收 Preview 和错误字符串。先检查错误，refresh 为 true 时主动刷新。不会创建分享|

Preview 可读取 config_version、card.title、card.desc、card.share_copy 和 card.image_url。调用时保留可选参数 `channel` 的默认值。预取成功后仍需检查分享回调。也可以直接分享，无需先预取。

玩家从系统面板选择应用。面板弹出无法证明玩家选择了哪个应用或已发送消息。

## 发送与回调

将 `CONFIG_ID` 替换为当前发送包体关联的已发布分享活动 ID。限定场景的活动请使用 ShareWithOptions 并传入对应场景 ID。

`Share(configId, onResult = null)` 适用于不限定场景的活动。`ShareWithOptions(configId, options, onResult = null)` 可传 ScenarioId、UserKey、RouteArgs。控件可根据 IsBusy 防止重复点击。

```csharp
RippleXA.Share("CONFIG_ID", result =>
{
    if (result.IsMock) return;
    if (result.Status == "failed") Debug.LogWarning(result.Error);
    else Debug.Log(result.Status);
});
```

Result 提供 ShareId、RefCode、CardId、ConfigVersion、Status、Error 和 IsMock。Android 拉起成功返回 unknown，iOS 可返回 dispatched 或 cancelled。不要据此发奖。

## 接收与身份

|入口|使用时机|
|---|---|
|`AttributionReceived`|先订阅再启用，组件销毁时解绑。检查 IsMock、Status、Reason，matched 时再读 AttributionId、Conversion 和路由|
|`EnableAttribution(openHost, shareHost, listenForLinks = true, readPlay = false, openEndpoint = null)`|传主机名。自动监听处理冷、热启动。主动读取 Play 默认关闭。可选 openEndpoint 传可信 Scheme 或 HTTPS 入口，含路径，不含查询串或片段|
|`HandleIncomingLink(url)`|手动转交完整 HTTPS 或显式授权的 Scheme 链接，布尔值只表示是否受理|
|`ReadPlayReferrer()`|接入 Play 依赖后主动读取|
|`HandlePlayReferrer(raw, clickSeconds = 0, installSeconds = 0)`|传内层查询串和可选秒级时间戳，结果通过归因事件返回|
|`TrackEvent(name, userKey, done)`|匹配后报 identify、register 或 tutorial。回调参数为错误字符串，成功为 null|
|`ClearAttribution()`|退出或切换账号时清理归因身份和凭证|

ShareId 在客户端发送请求前生成。要确认正式邀请已创建，请排除 Mock，检查返回的 RefCode 和 ConfigVersion。分享结果与事件回执单独处理。参阅 [错误排查](../Unity/Lite/README.md#错误排查) 和 [数据与隐私](privacy.md)。
