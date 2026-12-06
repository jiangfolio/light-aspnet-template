namespace Light.Application.Common;

/// <summary>
/// 统一 API 响应包络。
/// </summary>
public sealed class ApiResponse<T>
{
    public int Code { get; init; }

    public string Message { get; init; } = "ok";

    public T? Data { get; init; }
}

/// <summary>
/// 包络构造辅助。
/// </summary>
public static class ApiResponse
{
    public static ApiResponse<T> Ok<T>(T? data = default, string message = "ok")
    {
        return new ApiResponse<T>
        {
            Code = 0,
            Message = message,
            Data = data,
        };
    }

    public static ApiResponse<object?> Ok(string message = "ok")
    {
        return new ApiResponse<object?>
        {
            Code = 0,
            Message = message,
            Data = null,
        };
    }

    public static ApiResponse<object?> Fail(int code, string message, object? data = null)
    {
        return new ApiResponse<object?>
        {
            Code = code,
            Message = message,
            Data = data,
        };
    }
}
