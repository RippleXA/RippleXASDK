# 快速开始

接入前请阅读 [SDK 使用许可](../LICENSE.md) 与 [数据与隐私](privacy.md)。遇到问题可按 [错误排查](troubleshooting.md) 自检。

**Unity Lite 内测**　受邀内测团队及其指定开发者可在约定项目内集成、修改和内部测试。正式生产使用及商业发行须另获授权。详见 [使用许可](../LICENSE.md)。

还没有已发布活动？先看[从创建游戏到发布活动](https://console.ripplexa.com/#/docs?topic=integration)。已有活动只想发送邀请时，完成本页即可，无需添加 Play 依赖或注册回流地址。

初始化会创建或读取本地安装标识。如果游戏要求先获得授权，请将下方 Awake 中的初始化移到授权成功后，在此之前禁用分享按钮。

当前源码要求 Unity 2020.1 或更高版本的 API。接入前请查看 [版本兼容性与验证记录](validation.md)。

## 1. 取得当前包体的接入代码

首次接入直接连接正式服务。请使用自己的测试活动和测试收件人。单击分享会创建真实邀请。

1. 在 Console 启用游戏，登记发送包体，创建分享卡片并发布落地页。创建分享活动，关联这张卡片、落地页和发送包体，发布活动。
2. 打开 [首次接入](https://console.ripplexa.com/#/dev/quickstart)，选择游戏、当前安装包、已发布活动和适用场景。点击「验证配置」，确认返回的版本和卡片标题正确。预取不创建分享。
3. 点击「复制代码」获取已填好参数的脚本。专属部署请使用自己的 Console 和分配的 SDK 源站。

| 脚本中的值 | 在 Console 哪里找 | 怎么填 |
| --- | --- | --- |
| `GAME_ID` | 首次接入 → 游戏 · Game ID | `Init` 的第一个参数。填写游戏 ID，不填游戏名称或密钥 |
| `RIPPLE_ID` | 首次接入 → 移动包体 · Ripple ID | `Init` 的第二个参数。填写当前运行游戏的**发送包体 ID**。Android 和 iOS 分别选择。包名、Bundle ID、商店 ID 都不能代替它 |
| `CONFIG_ID` | 首次接入 → 活动 · Config ID | 填写已关联该发送包体的已发布活动 ID，不填分享卡片或落地页的 ID |
| `ScenarioId` | 首次接入 → 场景 | 不限场景时留空。有限制时选中实际场景，复制的代码会自动传入它 |

## 2. 在 Unity 绑定分享按钮

下载 [RippleXA.cs](../RippleXA.cs)，放到 `Assets/RippleXA/`。切换构建目标到 Android 或 iOS。核对实际安装包的 `Application.identifier` 与 Console 登记的 Android 包名或 iOS Bundle ID 完全一致。两个平台分别生成脚本，按构建目标使用对应配置，同一工程只保留一个 `InviteButton` 类。

优先使用 Console 生成的脚本。手动接入时，把下方三个大写占位符替换成上表的真实值，按活动填写场景。将脚本保存为 `Assets/InviteButton.cs`。

```csharp
using UnityEngine;

public sealed class InviteButton : MonoBehaviour
{
    void Awake()
    {
        RippleXA.Init(
            "GAME_ID",     // 游戏 ID
            "RIPPLE_ID",   // 当前发送包体的 Ripple ID
            RippleXA.Environment.Production,
            "https://sdk.ripplexa.com");
    }

    public void ShareInvite()
    {
        if (RippleXA.IsBusy) return;
        RippleXA.ShareWithOptions("CONFIG_ID",
            new RippleXA.ShareOptions { ScenarioId = "" },
            result => Debug.Log(result.Error ?? result.Status));
    }
}
```

把脚本挂到首场景中已启用的 GameObject。在分享按钮的 **On Click()** 点 **+**，拖入该对象，选择 **InviteButton → ShareInvite()**。若项目已在其他地方调用 `Init`，只保留一处初始化。不限场景且不需要回调时，按钮方法里只需调用 `RippleXA.Share("CONFIG_ID");`。

## 3. 验证首次真实分享

`Init` 只初始化本地状态。请在真机点击分享，选择测试会话并发送，确认收件人能从新链接打开正确的落地页。编辑器只显示预览框，不能代替真机验收。若没有弹出面板，先看 Unity 日志的错误码，再按 [错误排查](troubleshooting.md) 核对发布版本、发送包体和场景。

收到链接后，按需继续接入 [已安装回流](deep-links.md) 或 [Google Play 首装](play-referrer.md)。两台设备如何对照结果见 [真机验收](testing.md)。

**可选的离线演示**　没有联网需求时才使用 [Demo](../Demo/)。保留 .meta 文件，在空场景中运行 SharePanel.prefab。它自行初始化 Mock，不能与正式脚本同时运行，也不会生成有效邀请。
