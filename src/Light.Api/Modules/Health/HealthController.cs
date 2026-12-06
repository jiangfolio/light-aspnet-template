using Light.Application.Common;
using Light.Application.Modules.Health.Services;
using Microsoft.AspNetCore.Mvc;

namespace Light.Api.Modules.Health;

/// <summary>
/// 健康检查接口。
/// </summary>
[ApiController]
[Route("api/v1/health")]
public sealed class HealthController : ControllerBase
{
    private readonly HealthService _healthService;

    public HealthController(HealthService healthService)
    {
        _healthService = healthService;
    }

    [HttpGet]
    public ApiResponse<object> Get()
    {
        return ApiResponse.Ok(_healthService.GetStatus());
    }
}
