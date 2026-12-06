namespace Light.Application.Modules.Health.Services;

/// <summary>
/// 健康检查业务。
/// </summary>
public sealed class HealthService
{
    public object GetStatus()
    {
        return new { status = "ok" };
    }
}
