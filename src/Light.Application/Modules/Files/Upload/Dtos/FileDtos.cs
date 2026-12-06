using System.ComponentModel.DataAnnotations;

namespace Light.Application.Modules.Files.Upload.Dtos;

/// <summary>上传 / 元信息响应 data。</summary>
public sealed class FileInfoData
{
    public required string ObjectKey { get; init; }

    public required string Filename { get; init; }

    public required string ContentType { get; init; }

    /// <summary>字节大小（数字字符串）。</summary>
    public required string Size { get; init; }

    /// <summary>统一下载地址，与存储驱动无关。</summary>
    public required string Url { get; init; }
}

/// <summary>按 object_key 操作的请求体。</summary>
public sealed class FileKeyBody
{
    [Required]
    [MinLength(1)]
    [MaxLength(512)]
    public string ObjectKey { get; set; } = string.Empty;
}

/// <summary>申请直传会话。</summary>
public sealed class PrepareUploadBody
{
    [Required]
    [MinLength(1)]
    [MaxLength(255)]
    public string Filename { get; set; } = string.Empty;

    [MaxLength(128)]
    public string ContentType { get; set; } = "application/octet-stream";

    /// <summary>声明大小（数字字符串）。</summary>
    [Required]
    public string Size { get; set; } = string.Empty;
}

/// <summary>直传准备结果。</summary>
public sealed class PrepareUploadData
{
    public required string ObjectKey { get; init; }

    public required string Filename { get; init; }

    public required string ContentType { get; init; }

    public required string Size { get; init; }

    public required string UploadMethod { get; init; }

    public required string UploadUrl { get; init; }

    public required Dictionary<string, string> UploadHeaders { get; init; }

    /// <summary>有效秒数（数字字符串）。</summary>
    public required string ExpiresIn { get; init; }

    /// <summary>True=S3 预签名直传，字节不经应用。</summary>
    public required bool Direct { get; init; }

    public required string Url { get; init; }
}
