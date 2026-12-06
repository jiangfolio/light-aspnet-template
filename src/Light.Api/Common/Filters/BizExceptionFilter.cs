using Light.Application.Common;
using Light.Domain.Common.Constants;
using Light.Domain.Common.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Light.Api.Common.Filters;

/// <summary>
/// 业务异常 → HTTP 200 + 非 0 code 包络。
/// </summary>
public sealed class BizExceptionFilter : IExceptionFilter
{
    private readonly ILogger<BizExceptionFilter> _logger;

    public BizExceptionFilter(ILogger<BizExceptionFilter> logger)
    {
        _logger = logger;
    }

    public void OnException(ExceptionContext context)
    {
        if (context.Exception is BizException biz)
        {
            context.Result = new ObjectResult(ApiResponse.Fail(biz.Code, biz.Message))
            {
                StatusCode = StatusCodes.Status200OK,
            };
            context.ExceptionHandled = true;
            return;
        }

        // 未处理异常：记日志，不泄堆栈
        _logger.LogError(context.Exception, "未处理异常");
        context.Result = new ObjectResult(ApiResponse.Fail(BizCodes.SystemError, "系统内部错误"))
        {
            StatusCode = StatusCodes.Status200OK,
        };
        context.ExceptionHandled = true;
    }
}
