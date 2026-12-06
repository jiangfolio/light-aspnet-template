using Microsoft.EntityFrameworkCore;

namespace Light.Infrastructure.Persistence;

/// <summary>
/// 应用 DbContext；业务实体后续按 Modules 挂载。
/// </summary>
public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // 1. 应用本程序集内 Fluent 配置（当前可为空）
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
