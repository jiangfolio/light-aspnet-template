namespace Light.Application.Modules.Files.Storage.Interfaces;

/// <summary>
/// 直传会话：S3 为预签名 URL，local 为同源 PUT 路径。
/// </summary>
public sealed class DirectUploadSession
{
    public required string ObjectKey { get; init; }

    public required string UploadUrl { get; init; }

    public string UploadMethod { get; init; } = "PUT";

    public Dictionary<string, string> UploadHeaders { get; init; } = new();

    public int ExpiresIn { get; init; }

    /// <summary>True 表示上传流量不经应用服务器（如 S3 预签名）。</summary>
    public bool Direct { get; init; }
}
