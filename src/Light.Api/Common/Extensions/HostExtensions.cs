using System.Text.Json;
using System.Text.Json.Serialization;
using Light.Api.Common.Filters;
using Light.Api.Common.Middleware;
using Light.Application;
using Light.Application.Common;
using Light.Application.Common.Options;
using Light.Domain.Common.Constants;
using Light.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

namespace Light.Api.Common.Extensions;

/// <summary>
/// 宿主侧 DI 与管道扩展。
/// </summary>
public static class HostExtensions
{
    public static WebApplicationBuilder AddLightApi(this WebApplicationBuilder builder)
    {
        // 1. 可选加载仓库根 .env
        // 2. 注册 Application / Infrastructure
        // 3. Controllers + 包络 Filter + snake_case JSON
        TryLoadEnvFile(builder.Environment.ContentRootPath);
        ApplyAppEnvOverrides(builder.Configuration);

        builder.Services.AddApplication(builder.Configuration);
        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddCors();

        builder.Services.AddControllers(options =>
            {
                options.Filters.Add<ValidationEnvelopeFilter>();
                options.Filters.Add<BizExceptionFilter>();
                options.Filters.Add<ApiResponseResultFilter>();
            })
            .AddJsonOptions(options =>
            {
                // 属性名下划线；字典键保持原样（upload_headers 含 Content-Type / x-amz-meta-*）
                options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
                options.JsonSerializerOptions.DictionaryKeyPolicy = null;
                options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
            });

        builder.Services.Configure<ApiBehaviorOptions>(options =>
        {
            // 关闭默认 400，改由 ValidationEnvelopeFilter 统一包络
            options.SuppressModelStateInvalidFilter = true;
        });

        builder.Services.AddOpenApi();
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options =>
        {
            // 1. 基本文档信息
            // 2. 启用注解友好的 Controller / Action 展示
            var name = builder.Configuration.GetSection(AppOptions.SectionName).Get<AppOptions>()?.Name
                       ?? "light-aspnet-template";
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = name,
                Version = "v1",
                Description = "统一包络 { code, message, data }；JSON 下划线；文件支持 local/s3",
            });
        });
        return builder;
    }

    public static WebApplication UseLightApi(this WebApplication app)
    {
        // 1. RequestId 中间件
        // 2. CORS（有配置时）
        // 3. 404/405 包络兜底
        // 4. Swagger + Controllers
        app.UseMiddleware<RequestContextMiddleware>();

        var appOptions = app.Configuration.GetSection(AppOptions.SectionName).Get<AppOptions>() ?? new AppOptions();
        var origins = appOptions.GetCorsOriginList();
        if (origins.Length > 0)
        {
            app.UseCors(policy =>
            {
                policy.WithOrigins(origins)
                    .AllowAnyHeader()
                    .WithMethods("GET", "POST", "PUT", "OPTIONS")
                    .AllowCredentials();
            });
        }

        app.UseStatusCodePages(async statusCodeContext =>
        {
            var context = statusCodeContext.HttpContext;
            if (context.Response.StatusCode is not (StatusCodes.Status404NotFound or StatusCodes.Status405MethodNotAllowed))
            {
                return;
            }

            if (context.Response.ContentLength is > 0 || context.Response.HasStarted)
            {
                return;
            }

            var code = context.Response.StatusCode == StatusCodes.Status404NotFound
                ? BizCodes.NotFound
                : BizCodes.MethodNotAllowed;
            var message = code == BizCodes.NotFound ? "资源不存在" : "方法不允许";
            context.Response.ContentType = "application/json; charset=utf-8";
            await context.Response.WriteAsJsonAsync(
                ApiResponse.Fail(code, message),
                new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
                });
        });

        // 开发环境启用 Swagger UI；Debug=true 时也开放，便于联调
        if (app.Environment.IsDevelopment() || appOptions.Debug)
        {
            app.MapOpenApi();
            app.UseSwagger();
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/swagger/v1/swagger.json", $"{appOptions.Name} v1");
                options.RoutePrefix = "swagger";
                options.DocumentTitle = $"{appOptions.Name} API";
            });
        }

        app.MapControllers();
        return app;
    }

    private static void TryLoadEnvFile(string contentRoot)
    {
        // 向上查找仓库根 .env（Api 在 src/Light.Api）
        var dir = new DirectoryInfo(contentRoot);
        for (var i = 0; i < 5 && dir is not null; i++)
        {
            var envPath = Path.Combine(dir.FullName, ".env");
            if (File.Exists(envPath))
            {
                DotNetEnv.Env.Load(envPath);
                return;
            }

            dir = dir.Parent;
        }
    }

    /// <summary>
    /// 将 APP_* 环境变量映射到 Options 配置节。
    /// </summary>
    private static void ApplyAppEnvOverrides(ConfigurationManager configuration)
    {
        // 1. 定义 APP_* → 配置键映射
        // 2. 仅当环境变量存在时覆盖
        var map = new Dictionary<string, string>
        {
            ["APP_NAME"] = "App:Name",
            ["APP_ENV"] = "App:Env",
            ["APP_DEBUG"] = "App:Debug",
            ["APP_CORS_ORIGINS"] = "App:CorsOrigins",
            ["APP_DATABASE_URL"] = "ConnectionStrings:Default",
            ["APP_STORAGE_DRIVER"] = "Storage:Driver",
            ["APP_STORAGE_LOCAL_ROOT"] = "Storage:LocalRoot",
            ["APP_STORAGE_MAX_SIZE_MB"] = "Storage:MaxSizeMb",
            ["APP_STORAGE_ALLOWED_EXTENSIONS"] = "Storage:AllowedExtensions",
            ["APP_STORAGE_PRESIGN_EXPIRE_SECONDS"] = "Storage:PresignExpireSeconds",
            ["APP_S3_ENDPOINT_URL"] = "Storage:S3EndpointUrl",
            ["APP_S3_ACCESS_KEY"] = "Storage:S3AccessKey",
            ["APP_S3_SECRET_KEY"] = "Storage:S3SecretKey",
            ["APP_S3_BUCKET"] = "Storage:S3Bucket",
            ["APP_S3_REGION"] = "Storage:S3Region",
            ["APP_S3_FORCE_PATH_STYLE"] = "Storage:S3ForcePathStyle",
            ["APP_REDIS_URL"] = "Redis:Url",
            ["APP_MQ_URL"] = "Mq:Url",
        };

        var overrides = new Dictionary<string, string?>();
        foreach (var (envKey, configKey) in map)
        {
            var value = Environment.GetEnvironmentVariable(envKey);
            if (!string.IsNullOrWhiteSpace(value))
            {
                overrides[configKey] = value;
            }
        }

        if (overrides.Count > 0)
        {
            configuration.AddInMemoryCollection(overrides);
        }
    }
}
