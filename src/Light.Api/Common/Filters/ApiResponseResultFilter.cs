using Light.Application.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Light.Api.Common.Filters;

/// <summary>
/// 将 Controller 返回的业务对象包装为统一包络（已是 ApiResponse 则透传）。
/// </summary>
public sealed class ApiResponseResultFilter : IResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        // 1. 仅处理 ObjectResult
        // 2. 已是 ApiResponse<> 则跳过
        // 3. 否则反射构造包络
        if (context.Result is not ObjectResult objectResult || objectResult.Value is null)
        {
            if (context.Result is ObjectResult { Value: null } empty)
            {
                empty.Value = ApiResponse.Ok();
                empty.StatusCode = StatusCodes.Status200OK;
            }

            return;
        }

        var valueType = objectResult.Value.GetType();
        if (valueType.IsGenericType && valueType.GetGenericTypeDefinition() == typeof(ApiResponse<>))
        {
            objectResult.StatusCode ??= StatusCodes.Status200OK;
            return;
        }

        var responseType = typeof(ApiResponse<>).MakeGenericType(valueType);
        var response = Activator.CreateInstance(responseType)!;
        responseType.GetProperty(nameof(ApiResponse<object>.Code))!.SetValue(response, 0);
        responseType.GetProperty(nameof(ApiResponse<object>.Message))!.SetValue(response, "ok");
        responseType.GetProperty(nameof(ApiResponse<object>.Data))!.SetValue(response, objectResult.Value);
        context.Result = new ObjectResult(response)
        {
            StatusCode = StatusCodes.Status200OK,
        };
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }
}
