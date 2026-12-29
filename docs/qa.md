# 真机验收与日志

准备发送设备 A 和接收设备 B。每条用例发一条新邀请。使用专门的测试会话和已发布的活动，记录时间、系统、应用版本和 SDK 版本。

## 按目标验收

|用例|操作|通过条件|
|---|---|---|
|首次发送|A 点击分享，选定会话并发送，B 点开消息|B 收到新链接，能打开预期页面。另核对社交平台实际展示的标题和图片|
|冷启动|B 已装应用且进程未运行，从落地页点打开|进入游戏，收到 matched，来源与入口一致|
|热启动|B 让游戏进入后台，从另一条邀请点打开|游戏恢复，收到新邀请的匹配结果|
|Google Play 首装|B 未安装，从落地页进入 Play 安装后首次启动|play_referrer 与 matched 同时出现，邀请与 A 对应|
|取消分享|A 打开面板后取消|没有消息发出，游戏允许再次操作，不发奖励|

Android 面板交接通常为 `unknown`。iOS 可返回 `dispatched` 或 `cancelled`。仅凭面板回调不能确认送达。Scheme 的来源为 `scheme`，HTTPS 在 Android 为 `app_link`、iOS 为 `universal_link`。

## 对照两端日志

将以下代码保存为 `InviteCheck.cs`。在发送端分享回调里调用 `InviteCheck.Sent(result)`，在接收端归因回调入口调用 `InviteCheck.Received(a)`。只在编辑器或开发构建输出。测试商店包若关闭了开发日志，可在内部测试界面查看相同字段。

```csharp
public static class InviteCheck
{
    static string Suffix(string value)
    {
        return string.IsNullOrEmpty(value) || value.Length <= 4
            ? "-" : "***" + value.Substring(value.Length - 4);
    }

    public static void Sent(RippleXA.Result result)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (!result.IsMock)
            UnityEngine.Debug.Log("send " + result.Status + " " + result.Error
                + " version=" + result.ConfigVersion + " ref=" + Suffix(result.RefCode));
#endif
    }

    public static void Received(RippleXA.Attribution a)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (!a.IsMock)
            UnityEngine.Debug.Log("receive " + a.Source + " " + a.Status + " " + a.Reason
                + " version=" + a.ConfigVersion + " ref=" + Suffix(a.RefCode));
#endif
    }
}
```

示意输出如下。结合测试时间和活动核对版本及尾号，尾号仅供排错，不能唯一识别玩家或作为奖励凭证。

```text
send unknown  version=7 ref=***K9p2
receive scheme matched  version=7 ref=***K9p2
```

## 按最后成功的一步排查

|最后观察到的现象|下一项检查|
|---|---|
|验证配置成功，面板没出现|看分享回调 Error，确认运行在真机，核对发送包体与场景|
|消息有链接但无图片|在另一会话分享全新链接，确认已发布图片可匿名访问，区分卡片抓取与链接跳转|
|点击打开仍在浏览器|用系统浏览器主动点按钮，复核 [系统注册与域名关联](platforms.md)|
|已进入游戏但无回调|确认先订阅后启用，冷启动地址或热启动事件已到达 Unity，再逐字核对入口|
|unmatched|记录 Reason，核对目标包体、本次活动版本和来源。安装场景另查 [Play 首装](play.md)|
|failed|记录 Reason，按 [错误排查](../Unity/Lite/README.md#错误排查) 核对依赖、网络及配置|

## 提交排查信息

复制以下模板。不要附完整链接、原始 Referrer、账号、令牌或整份设备日志。

```text
测试时间与时区 / 环境 / 活动版本
系统与设备 / 应用版本 / Unity 与 SDK 版本
用例与操作 / 预期结果 / 最后成功的一步
发送状态与错误 / 接收来源、状态与原因 / 邀请尾号
```
