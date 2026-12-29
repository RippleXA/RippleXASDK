# Unity Lite 开发者指南

[SDK 使用许可](../LICENSE.md) · [数据与隐私](privacy.md)

供 RippleXA 客户和受托开发者集成、修改并随游戏商用分发。禁止单独转售或分发 SDK。

将一个 [RippleXA.cs](../Unity/Lite/RippleXA.cs) 放进 Unity，从 [首次接入](https://console.ripplexa.com/#/dev/quickstart) 复制当前发送包体和已发布活动的正式环境代码，直接验证真实分享。需要接收邀请时，另行配置链接与安装来源。

第一次使用 Console？从[从创建游戏到发布活动](https://console.ripplexa.com/#/docs?topic=integration)。活动已发布时，按下表选择一条路径。

## 选择接入路径

|目标|从哪里开始|验收依据|
|---|---|---|
|只发送文本和链接|[快速开始](../Unity/Lite/README.md#快速开始) → [联网配置](../Unity/Lite/README.md#联网配置)|接收端收到可访问的真实分享链接|
|邀请好友进房|[场景和预取](../Unity/Lite/README.md#场景和预取) → [邀请示例](examples.md)|回调匹配，游戏服务端批准入房|
|接收已安装用户|[平台配置](platforms.md) → [接收归因](../Unity/Lite/README.md#接收归因)|冷启动、热启动均有匹配回调|
|接收新安装用户|[Google Play Install Referrer](play.md)|测试轨道首次启动匹配安装来源|
|测试交付|[真机验收与日志](qa.md)|发送和接收记录能够对应同一条邀请|

## 从分享按钮到回流

1. 发送包体使用自己的 Game ID 和 Ripple ID 初始化。Config ID 选定已发布活动，限定场景时同时传 Scenario ID。
2. 发送方创建分享，系统面板发送文案和链接。社交平台自行抓取分享页 OG 信息，卡片图片不作为附件发送。
3. 好友点击链接后进入落地页或打开应用。接收包体按自己的 Ripple ID 初始化，向服务端解析有效来源。
4. 游戏根据归因回调执行授权检查。新注册、完成教程等事件只在对应业务发生时上报。

## 开发参考

[API 与回调](api.md) · [数据与隐私](privacy.md) · [错误排查](../Unity/Lite/README.md#错误排查) · [验证记录](../Unity/Lite/README.md#验证记录) · [更新记录](../CHANGELOG.md)

Unity Lite 0.2.4 支持自定义 Scheme 回流。请先按 [平台配置](platforms.md) 注册并传入可信入口。
