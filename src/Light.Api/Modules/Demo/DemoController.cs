using Light.Application.Common;
using Light.Application.Modules.Demo.Dtos;
using Light.Application.Modules.Demo.Services;
using Microsoft.AspNetCore.Mvc;

namespace Light.Api.Modules.Demo;

/// <summary>
/// Demo：示范 GET query / POST body，不用 path 变量。
/// </summary>
[ApiController]
[Route("api/v1/demo")]
public sealed class DemoController : ControllerBase
{
    private readonly DemoService _demoService;

    public DemoController(DemoService demoService)
    {
        _demoService = demoService;
    }

    [HttpGet("echo")]
    public ApiResponse<EchoData> EchoGet([FromQuery] EchoRequest query)
    {
        return ApiResponse.Ok(_demoService.BuildEcho(query.Message, query.Count));
    }

    [HttpPost("echo")]
    public ApiResponse<EchoData> EchoPost([FromBody] EchoRequest body)
    {
        return ApiResponse.Ok(_demoService.BuildEcho(body.Message, body.Count));
    }
}
