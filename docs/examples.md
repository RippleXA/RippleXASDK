# 邀请好友与奖励

## 普通分享

把 [快速开始](../Unity/Lite/README.md#快速开始) 的 InviteButton 挂到启动对象。正式环境按 [联网配置](../Unity/Lite/README.md#联网配置) 初始化。活动未限定场景时按钮调用 `RippleXA.Share("cfg_invite")` 即可。

## 组队邀请

将活动路由设为 team_invite，允许 room 参数。先确认服务端已启用该配置。在已初始化的组件中增加方法，将按钮绑定到 InviteRoom。房间号使用游戏服务端分配的短标识。

```csharp
public void InviteRoom()
{
    if (RippleXA.IsBusy) return;
    var options = new RippleXA.ShareOptions {
        ScenarioId = "scn_invite",
        RouteArgs = new System.Collections.Generic.Dictionary<string,string> {
            { "room", "A12" }
        }
    };
    RippleXA.ShareWithOptions("cfg_invite", options, r => Debug.Log(r.Status));
}
```

接收端复用 [接收归因](../Unity/Lite/README.md#接收归因) 的 OnInvite。匹配后校验 RouteName、room 和当前登录用户。房间关闭或权限不足时返回大厅。不要直接执行路由中携带的 URL。

## 邀请注册奖励

1. 新用户完成真实注册后，按 [业务事件](../Unity/Lite/README.md#业务事件) 上报 register。
2. 游戏服务端独立验证邀请关系、注册资格和防自邀规则。用活动与被邀请用户等业务唯一键保证重复请求不重复发奖。
3. 🔴 Lite 不提供奖励结算。未建立可信服务端核验前，只展示待确认状态。Mock、unmatched、重复事件回执和系统分享回调都不能作为派奖依据。
