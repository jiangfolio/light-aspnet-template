using System.ComponentModel.DataAnnotations;

namespace Light.Application.Modules.Demo.Dtos;

/// <summary>Echo 查询 / 请求体字段。</summary>
public sealed class EchoRequest
{
    /// <summary>消息正文；空白在服务层按业务码 1001 拒绝。</summary>
    [Required(AllowEmptyStrings = true)]
    [MaxLength(200)]
    public string Message { get; set; } = string.Empty;

    /// <summary>重复次数（数字字符串，1-20）。</summary>
    [Required]
    public string Count { get; set; } = "1";
}

/// <summary>Echo 响应 data。</summary>
public sealed class EchoData
{
    public required string Message { get; init; }

    public required string Count { get; init; }

    public required string Result { get; init; }
}
