# Caching（Redis 预留）

接入步骤概要：

1. 在配置 `Redis:Url` / 环境变量 `APP_REDIS_URL` 写入连接串
2. 引入 StackExchange.Redis（或等价客户端）
3. 在 `DependencyInjection.AddInfrastructure` 中注册 `IConnectionMultiplexer`，并在关停时释放
4. 在 Application 增加端口（如 `ICache` / `IDistributedLock`），本目录提供实现
