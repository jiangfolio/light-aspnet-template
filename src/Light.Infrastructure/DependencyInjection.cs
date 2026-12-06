using Light.Application.Modules.Files.Storage.Interfaces;
using Light.Application.Modules.Files.Storage.Options;
using Light.Infrastructure.Modules.Files.Storage.Local;
using Light.Infrastructure.Modules.Files.Storage.S3;
using Light.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Light.Infrastructure;

/// <summary>
/// Infrastructure 层 DI 注册。
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // 1. 注册 EF Core + MySQL
        // 2. 按 Storage:Driver 注册 IFileStorage
        // 3. Redis / MQ 仅保留配置绑定（客户端未接入）
        var connectionString =
            configuration.GetConnectionString("Default")
            ?? configuration["APP_DATABASE_URL"]
            ?? "Server=127.0.0.1;Port=3306;Database=light;User=root;Password=root;";

        services.AddDbContext<AppDbContext>(options =>
        {
            options.UseMySql(
                connectionString,
                new MySqlServerVersion(new Version(8, 0, 36)));
        });

        services.AddSingleton<IFileStorage>(sp =>
        {
            var storageOptions = sp.GetRequiredService<IOptions<StorageOptions>>().Value;
            var driver = (storageOptions.Driver ?? "local").Trim().ToLowerInvariant();
            return driver switch
            {
                "local" => new LocalFileStorage(storageOptions.LocalRoot),
                "s3" => new S3FileStorage(storageOptions),
                _ => throw new StorageConfigException($"不支持的 storage driver: {driver}"),
            };
        });

        return services;
    }
}
