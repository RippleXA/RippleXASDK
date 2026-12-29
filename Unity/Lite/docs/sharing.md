# 场景和预取

需要展示分享文案、验证已发布版本或限定场景时，可用以下两个方法替换 `InviteButton` 内的分享方法，将 `CONFIG_ID` 和 `scn_invite` 换成实际活动和场景 ID。预取是可选步骤。直接分享时使用相同的场景 ID 即可。

```csharp
const string Config = "CONFIG_ID";
const string Scenario = "scn_invite";

void Start()
{
    RippleXA.Prefetch(Config, (preview, error) =>
    {
        if (error != null) { Debug.LogWarning(error); return; }
        Debug.Log(preview.card.title + " / " + preview.config_version);
    }, scenarioId: Scenario);
}

public void ShareInvite()
{
    if (RippleXA.IsBusy) return;
    RippleXA.ShareWithOptions(Config, new RippleXA.ShareOptions
    {
        ScenarioId = Scenario
    }, result => Debug.Log(result.Error ?? result.Status));
}
```

- `Prefetch` 返回卡片、版本字符串、语言和缓存时长。接入方只需处理回调错误。预取不会生成分享链接，也不上传安装 ID。
- 仅缓存最近一组完整请求参数对应的预览，最长 300 秒。需要立即检查新版本时传 `refresh: true`。回调在 Mock 和缓存命中时可能同步执行。示例仅打印诊断信息，实际界面可以根据结果决定是否启用按钮。
- 每次点击都会请求新的分享链接，以创建分享返回的版本为准。可从 `Result` 读取 `ShareId`、`RefCode`、`ConfigVersion`、`CardId`、`Status`、`Error`、`IsMock`。不要把分享回调作为发奖依据。

## 附带邀请参数

在 Console 发布路由名称和允许的参数名后，再把这些字段加入 `ShareOptions`。下例假设允许参数 `room`。

```csharp
var options = new RippleXA.ShareOptions
{
    ScenarioId = "scn_invite",
    UserKey = "player_01",
    RouteArgs = new System.Collections.Generic.Dictionary<string, string>
    {
        { "room", "A12" }
    }
};
RippleXA.ShareWithOptions("CONFIG_ID", options);
```

`UserKey` 可省略，仅传经授权的业务匿名标识，最多 128 字节。路由参数最多 10 对，键和值各限 1–128 个 ASCII 字母、数字、下划线或短横线。不要传联系方式、凭证或任意跳转地址。接收方必须再校验目标和用户权限。

## 系统面板

|平台|交接及回调|
|---|---|
|Android|通过 Intent 交给系统选择器。拉起后为 `unknown`，启动失败为 `failed`|
|iOS|导出 Xcode 时生成 `Libraries/RippleXALite.mm` 并加入 UnityFramework。面板回调为 `dispatched`、`cancelled` 或 `failed`|
|Unity Editor|使用预览框，关闭后为 `unknown`。真实环境下仍可能创建分享和上报事件，离线演示请使用 Mock|

`dispatched` 和 `unknown` 均不能证明收件人打开或分享送达。iOS 桥接源码位于 [RippleXA.cs](../RippleXA.cs) 末尾，需要 iOS Build Support 和 Xcode。移除 SDK 后请干净导出，避免残留旧桥接文件。
