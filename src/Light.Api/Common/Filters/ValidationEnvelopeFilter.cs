using Light.Application.Common;
using Light.Domain.Common.Constants;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Light.Api.Common.Filters;

/// <summary>
/// 模型校验失败 → HTTP 200 + code 400 包络。
/// </summary>
public sealed class ValidationEnvelopeFilter : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        if (context.ModelState.IsValid)
        {
            return;
        }

        // 1. 收集字段错误（仅 loc/type，避免泄露内部细节）
        // 2. 返回统一包络
        var errors = context.ModelState
            .Where(x => x.Value is { Errors.Count: > 0 })
            .SelectMany(x => x.Value!.Errors.Select(_ => new
            {
                loc = x.Key,
                type = "validation_error",
            }))
            .ToList();

        context.Result = new ObjectResult(ApiResponse.Fail(
            BizCodes.ValidationError,
            "请求参数无效",
            new { errors }))
        {
            StatusCode = StatusCodes.Status200OK,
        };
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
    }
}
