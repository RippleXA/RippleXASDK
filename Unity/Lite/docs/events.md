# 业务事件

真实归因匹配后，在实际业务动作发生时调用。支持 `identify`、`register`、`tutorial`。退出或切换账号时调用 `RippleXA.ClearAttribution()`，清除当前归因身份和凭证。该调用不重置安装标识，也不会撤回已发给服务端的事件。

```csharp
RippleXA.TrackEvent("register", "player_01", error =>
{
    if (error != null) Debug.LogWarning(error);
});
```

成功接收或确认重复时 error 为 null。服务端拒绝当前事件时返回具体错误码。请勿把 HTTP 200 当成全部事件已入账。支付确认和退款由游戏后端处理。

|触发点|对应请求|次数|
|---|---|---|
|Init|本地初始化|0|
|可选预取|POST `/v1/configs/resolve`|0 或 1|
|真实分享|POST `/v1/shares`|每次点击 1 次|
|系统面板返回后|POST `/v1/events`，分享结果|尝试 1 次异步上报|
|有效链接或安装线索|POST `/v1/attributions/resolve`|每条接受的线索通常 1 次|
|归因后的业务事件|POST `/v1/events`，业务事件|每次调用通常 1 次|
