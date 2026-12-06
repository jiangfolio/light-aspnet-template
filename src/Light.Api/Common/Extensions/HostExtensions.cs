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
    /// <summary>
    /// 在 CreateBuilder 之前载入仓库根 .env，使 Storage__* / ConnectionStrings__* 等进入环境变量配置源。
    /// </summary>
    public static void LoadDotEnv(string startDirectory)
    {
        var dir = new DirectoryInfo(startDirectory);
        for (var i = 0; i < 6 && dir is not null; i++)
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

    public static WebApplicationBuilder AddLightApi(this WebApplicationBuilder builder)
    {
        // 1. 注册 Application / Infrastructure（配置已由环境变量 / appsettings 提供）
        // 2. Controllers + 包络 Filter + snake_case JSON
        // 3. Swagger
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
}
