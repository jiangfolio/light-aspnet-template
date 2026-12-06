# Messaging（MQ 预留）

接入步骤概要：

1. 在配置 `Mq:Url` / 环境变量 `APP_MQ_URL` 写入连接串
2. 引入对应客户端（如 RabbitMQ.Client）
3. Producer 在本模块实现 Application 端口；Consumer 建议独立 Worker 宿主
4. 在 `DependencyInjection.AddInfrastructure` 中注册并处理优雅关闭
