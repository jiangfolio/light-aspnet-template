<div align="center">

# light-aspnet-template

**可扩展的 ASP.NET Core 项目模板**

统一响应包络 · local/S3 文件直传 · Clean Architecture · 模块/子模块分包 · 前后端分离预留

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-10-512BD4)](https://learn.microsoft.com/aspnet/core/)
[![EF Core](https://img.shields.io/badge/EF%20Core-MySQL-4479A1?logo=mysql&logoColor=white)](https://github.com/PomeloFoundation/Pomelo.EntityFrameworkCore.MySql)
[![License](https://img.shields.io/badge/License-Apache_2.0-blue.svg)](./LICENSE)

</div>

---

## 特性

| 能力 | 说明 |
| --- | --- |
| 开箱即用 | `make restore && make dev`；Swagger / 健康检查 / Demo / 文件上传可直接试 |
| 统一包络 | HTTP JSON 统一 `{ code, message, data }`；校验失败 / 业务错 / 404·405 同结构 |
| 文件引擎 | `local` / `s3` 可切换；S3 **预签名直传**（字节不经应用）；前端协议一致 |
| ORM | EF Core + MySQL（Pomelo）；`AppDbContext` + 初始迁移可跑通 |
| 分层 + 模块 | Clean Architecture 四层；业务按 `Modules/{模块}/{子模块}/...` 纵向对齐 |
| 可扩展插槽 | Caching（Redis）/ Messaging（MQ）预留 · `frontend/` · Options / DI 钩子 |
| 开发 / 生产分流 | 开发用 `Makefile`；生产用 `Dockerfile` + `compose.prod.yml`（不经 make） |

目录组织对齐常见 ASP.NET 实践：Clean Architecture 分层 + 模块化分包（Controller → Service → Interface → Infrastructure 实现）。

## 技术选型

- 运行时：.NET 10 · [ASP.NET Core](https://learn.microsoft.com/aspnet/core/)
- ORM：[EF Core](https://learn.microsoft.com/ef/core/) · [Pomelo MySQL](https://github.com/PomeloFoundation/Pomelo.EntityFrameworkCore.MySql)
- 配置：`appsettings.json` + `.env`（ASP.NET `__` 层级环境变量）
- 存储：本地磁盘 / S3·MinIO（AWSSDK.S3 预签名）
- 文档：Swashbuckle（Swagger UI）
- 测试：xUnit · `Microsoft.AspNetCore.Mvc.Testing`

```text
.
├── src/
│   ├── Light.Api/                 # 宿主：Program、Filters、Middleware、Modules/*/Controller
│   ├── Light.Application/         # 用例：Modules/*/Services、Dtos、Interfaces
│   ├── Light.Domain/              # 领域：Exceptions、Constants、Entities 预留
│   └── Light.Infrastructure/      # Persistence（EF）、Modules/Files/Storage、Caching/Messaging 预留
├── tests/Light.Api.Tests/         # 按 Modules 对齐的集成测试
├── frontend/                      # 前端预留（OpenAPI / Swagger 生成 client）
├── compose.yml                    # 本地 / 开发编排
├── compose.prod.yml               # 生产编排（不经 Makefile）
├── Makefile                       # 仅开发便利入口
├── .env.example
├── Directory.Build.props
├── Light.sln
└── README.md
```

依赖方向：`Api → Application + Infrastructure`；`Infrastructure → Application + Domain`；`Application → Domain`。  
业务按 **`Modules/{模块}/{子模块}/`** 组织，各层同名路径对齐；横切（包络、中间件、DbContext）放层内 `Common` / `Persistence`。

## 环境要求

| 项 | 说明 |
| --- | --- |
| .NET SDK | ≥ 10.0 |
| Make | 开发命令入口 |
| MySQL | 迁移 / 持久化（无库时仍可跑 health / demo / local 文件） |
| Docker | 可选；生产 / `make up` 联调 |

## 开箱体验

```bash
make restore   # 无 .env 时从 .env.example 复制；dotnet restore
make dev       # 热重载：http://127.0.0.1:5080
make test      # 全部测试
make migrate   # 应用 EF 迁移（需可连 MySQL）
make help      # 更多命令
```

端口：`make dev HOST=127.0.0.1 PORT=5081`

| 地址 | 说明 |
| --- | --- |
| http://127.0.0.1:5080/swagger | Swagger UI |
| http://127.0.0.1:5080/swagger/v1/swagger.json | OpenAPI |
| http://127.0.0.1:5080/api/v1/health | 健康检查 |

```bash
curl -s http://127.0.0.1:5080/api/v1/health
# {"code":0,"message":"ok","data":{"status":"ok"}}
```

## API 约定

### 统一包络

业务 JSON 接口（含校验失败、业务错误；404/405 同结构）均走：

```json
{ "code": 0, "message": "ok", "data": { } }
```

| 场景 | HTTP | code |
| --- | --- | --- |
| 成功 | 200 | `0` |
| 业务失败（`BizException`） | 200 | 非 0 |
| 入参校验失败 | 200 | `400` |
| 路由不存在 / 方法不允许 | 404 / 405 | `404` / `405` |
| 未处理异常 | 200 | `-1`（不泄堆栈） |

Controller 返回 `ApiResponse.Ok(...)` 或抛出 `BizException`。  
字段：**下划线**命名；边界数字用**数字字符串**；优先 GET / POST；查询走 query、提交走 body。

### 文件上传（local / s3 前端无感）

S3 使用预签名直传，文件字节**不经**应用服务器。推荐流程：

1. `POST /api/v1/files/prepare` → `upload_url` / `upload_headers` / `object_key`
2. 客户端 `PUT` 到 `upload_url`（S3 为预签名绝对地址，`direct=true`；local 为同源 `/files/direct`）
3. `POST /api/v1/files/complete` → 统一文件信息

| 方法 | 路径 | 说明 |
| --- | --- | --- |
| POST | `/api/v1/files/prepare` | 申请直传 |
| PUT | `/api/v1/files/direct` | 仅 local 直传落盘（协议例外，见注释） |
| POST | `/api/v1/files/complete` | 直传完成确认 |
| POST | `/api/v1/files/upload` | multipart 中转（小文件） |
| GET | `/api/v1/files/meta` | 元信息 |
| GET | `/api/v1/files/download` | 文件流（非 JSON 包络） |
| POST | `/api/v1/files/delete` | 删除 |

下载 `url` 始终为 `/api/v1/files/download?...`。S3 请为 bucket 配置 CORS（允许前端源 PUT）。  
驱动切换：`.env` 中 `Storage__Driver=local|s3`（对应 `Storage:Driver`）。

### 其它示例

| 方法 | 路径 | 说明 |
| --- | --- | --- |
| GET | `/api/v1/health` | 存活 |
| GET / POST | `/api/v1/demo/echo` | 约定示范（query / body） |

## 配置

主配置：[`src/Light.Api/appsettings.json`](src/Light.Api/appsettings.json)。  
仓库根 [`.env.example`](.env.example) 使用 ASP.NET 惯例：节名与键用 `__` 分隔（`Storage:Driver` → `Storage__Driver`），由 Configuration 自动绑定。

| 变量 | 说明 |
| --- | --- |
| `ASPNETCORE_ENVIRONMENT` | 宿主环境（Development / Production） |
| `ConnectionStrings__Default` | MySQL 连接串 |
| `App__Name` / `App__Debug` / `App__CorsOrigins` | 应用名、调试、CORS |
| `Storage__Driver` | `local` \| `s3` |
| `Storage__LocalRoot` | 本地上传目录 |
| `Storage__S3*` | Endpoint / Key / Bucket / Region / ForcePathStyle |
| `Redis__Url` / `Mq__Url` | 预留 |

## 生产部署

**不要用 Makefile 部署。** 生产走镜像与编排。

```bash
docker compose -f compose.prod.yml up -d --build
```

| 项 | 说明 |
| --- | --- |
| 镜像 | [`src/Light.Api/Dockerfile`](src/Light.Api/Dockerfile) |
| 编排 | [`compose.prod.yml`](compose.prod.yml) |
| 配置 | `ASPNETCORE_ENVIRONMENT=Production`、`App__Debug=false`；密钥由编排 / 密钥管理注入 |

## 扩展预留

| 能力 | 位置 |
| --- | --- |
| ORM / DB | `src/Light.Infrastructure/Persistence/` · `make migrate` · `ConnectionStrings__Default` |
| Redis | `src/Light.Infrastructure/Modules/Caching/` · `Redis__Url` |
| MQ | `src/Light.Infrastructure/Modules/Messaging/` · `Mq__Url` |
| 前端 | `frontend/` · CORS `App__CorsOrigins` · Swagger / OpenAPI 生成 client |

在 [`src/Light.Infrastructure/DependencyInjection.cs`](src/Light.Infrastructure/DependencyInjection.cs) 与 [`src/Light.Application/DependencyInjection.cs`](src/Light.Application/DependencyInjection.cs) 中接线。

## License

[Apache License 2.0](./LICENSE)
