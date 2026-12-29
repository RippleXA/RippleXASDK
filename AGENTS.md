# RippleXA Unity Lite 接入指引

1. 先读 [开发指南](docs/index.md)、[Unity 示例](Unity/Lite/README.md) 和 [已知限制](Unity/Lite/README.md#已知限制)。核对 RippleXA.cs 的 Version 与目标版本。
2. 检查宿主启动对象、程序集、现有链接和 Play 采集器。避免重复初始化或重复监听。保留已有 Manifest、签名和构建配置。
3. 默认用 Production 接入已发布活动，先验证发送包体和场景。只有明确需要离线演示时才用 Mock。缺少真实 ID 或域名时保留占位符并说明，不得猜测配置或写入管理凭据。
4. 按 [平台配置](docs/platforms.md) 分别验证 Android 和 iOS。仅在已授权测试目标上发送分享。记录版本、错误码和脱敏结果，区分模拟、编译、真机与服务端验收。
5. 修改 SDK 时同时更新接入文档、API 参数和 CHANGELOG。运行 `node scripts/check-docs.mjs`。
