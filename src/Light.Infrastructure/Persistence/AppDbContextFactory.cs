using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Light.Infrastructure.Persistence;

/// <summary>
/// 设计时 DbContext 工厂，供 dotnet ef 使用。
/// </summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        // 1. 读取环境变量或默认本地连接串
        // 2. 固定 ServerVersion，避免设计时连库 AutoDetect
        var connectionString =
            Environment.GetEnvironmentVariable("APP_DATABASE_URL")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? "Server=127.0.0.1;Port=3306;Database=light;User=root;Password=root;";

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseMySql(
            connectionString,
            new MySqlServerVersion(new Version(8, 0, 36)));

        return new AppDbContext(optionsBuilder.Options);
    }
}
