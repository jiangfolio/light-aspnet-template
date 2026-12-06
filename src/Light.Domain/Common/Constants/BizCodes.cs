namespace Light.Domain.Common.Constants;

/// <summary>
/// 通用与示例业务码；各模块可再定义专用常量。
/// </summary>
public static class BizCodes
{
    public const int Ok = 0;
    public const int SystemError = -1;
    public const int ValidationError = 400;
    public const int NotFound = 404;
    public const int MethodNotAllowed = 405;

    /// <summary>Demo：空消息。</summary>
    public const int DemoEmptyMessage = 1001;

    /// <summary>Files：参数非法。</summary>
    public const int FileInvalid = 2001;

    /// <summary>Files：超出大小限制。</summary>
    public const int FileTooLarge = 2002;

    /// <summary>Files：对象不存在。</summary>
    public const int FileNotFound = 2004;
}
