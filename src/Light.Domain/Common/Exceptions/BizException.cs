namespace Light.Domain.Common.Exceptions;

/// <summary>
/// 业务异常：由上层映射为统一包络（HTTP 200 + 非 0 code）。
/// </summary>
public class BizException : Exception
{
    public int Code { get; }

    public BizException(int code, string message) : base(message)
    {
        Code = code;
    }
}
