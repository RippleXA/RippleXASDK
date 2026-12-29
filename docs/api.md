# API 与回调

所有方法通过静态类 `RippleXA` 在 Unity 主线程调用。见 [联网配置](../Unity/Lite/README.md#联网配置) 的参数表。不要将 Console 凭据放入游戏。

## 初始化与配置

|调用|输入与返回|
|---|---|
|`Init(gameId, rippleId, environment, apiOrigin = null, locale = null)`|手动初始化。Mock 可省略源站。Sandbox 和 Production 要求显式 HTTPS 地址。初始化后用 IsInitialized 检查状态|
|`Prefetch(configId, done, scenarioId = "", channel = "", refresh = false)`|done 接收 Preview 和错误字符串。先检查错误，refresh 为 true 时主动刷新。不会创建分享|

Preview 可读取 config_version、card.title、card.desc、card.share_copy 和 card.image_url。调用时保留可选参数 `channel` 的默认值。预取成功后仍需检查分享回调。也可以直接分享，无需先预取。

玩家从系统面板选择应用。面板弹出无法证明玩家选择了哪个应用或已发送消息。

## 参数与预取回调

|参数或字段|类型|使用方式|
|---|---|---|
|gameId、rippleId、configId|string|游戏、当前包体、活动的 ID，各最多 20 个 UTF-8 字节|
|environment、apiOrigin|RippleXA.Environment、string|正式环境用 Production 和分配的 HTTPS 源站，不含接口路径|
|locale|string|默认 null，自动选择语言。显式指定时传 BCP 47 标签|
|IsInitialized、IsBusy|bool|分别表示已完成本地初始化和正在处理分享，均不表示网络验证成功|
|done|Action&lt;RippleXA.Preview, string&gt;|先检查第二个参数是否为 null。缓存命中可能同步回调，提前准备好界面|
|config_id、config_version、card_id、locale|string|活动、发布版本、卡片、实际语言。版本作为字符串比较|
|cache_ttl_seconds|int|服务返回的缓存秒数。Lite 至多缓存 300 秒，refresh 为 true 时主动刷新|
|card|RippleXA.Card|share_copy 是分享文案，title、desc、image_url 用于预览|

[场景与预取代码](../Unity/Lite/README.md#场景和预取) 演示如何将相同的场景传给预取和分享。每次分享都会创建新链接，请以本次返回的版本为准。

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

## 回调字段速查

|回调|字段|解释|
|---|---|---|
|Action&lt;RippleXA.Result&gt;|Status、Error|面板交接状态和失败原因。先排除 IsMock，再检查 failed|
|分享和归因|RefCode、ConfigVersion、CardId|邀请、发布版本和卡片。失败时可能为空|
|Action&lt;RippleXA.Attribution&gt;|Source、Status、Reason|来源、解析结果和原因。只有 matched 才进入业务判断|
|归因匹配|AttributionId、ConfigId、LandingPageId、Conversion|归因记录、活动、落地页和转化类型，直接打开时可能没有落地页|
|路由|RouteName、RouteArgs|路由名和字符串字典。先判空，再按游戏允许列表校验，见 [邀请进房](examples.md)|

[双机验收](qa.md) 提供可复制的脱敏日志工具。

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

每次 TrackEvent 调用都会创建新事件 ID。回执丢失时不要直接循环重发。ClearAttribution 不会取消链接监听或删除安装标识。

ShareId 在客户端发送请求前生成。要确认正式邀请已创建，请排除 Mock，检查返回的 RefCode 和 ConfigVersion。分享结果与事件回执单独处理。参阅 [错误排查](../Unity/Lite/README.md#错误排查) 和 [数据与隐私](privacy.md)。
