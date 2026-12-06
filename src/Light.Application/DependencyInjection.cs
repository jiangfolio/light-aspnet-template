using Light.Application.Common.Options;
using Light.Application.Modules.Caching.Options;
using Light.Application.Modules.Demo.Services;
using Light.Application.Modules.Files.Storage.Options;
using Light.Application.Modules.Files.Upload.Services;
using Light.Application.Modules.Health.Services;
using Light.Application.Modules.Messaging.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Light.Application;

/// <summary>
/// Application 层 DI 注册。
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        // 1. 绑定 Options
        // 2. 注册应用服务
        services.Configure<AppOptions>(configuration.GetSection(AppOptions.SectionName));
        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));
        services.Configure<RedisOptions>(configuration.GetSection(RedisOptions.SectionName));
        services.Configure<MqOptions>(configuration.GetSection(MqOptions.SectionName));

        services.AddScoped<HealthService>();
        services.AddScoped<DemoService>();
        services.AddScoped<FileUploadService>();

        return services;
    }
}
