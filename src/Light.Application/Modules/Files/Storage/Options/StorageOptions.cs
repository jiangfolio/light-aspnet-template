namespace Light.Application.Modules.Files.Storage.Options;

/// <summary>
/// 对象存储配置（local / s3）。
/// </summary>
public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>驱动：local | s3。</summary>
    public string Driver { get; set; } = "local";

    public string LocalRoot { get; set; } = "./data/uploads";

    public int MaxSizeMb { get; set; } = 10;

    public string AllowedExtensions { get; set; } = "jpg,jpeg,png,gif,webp,pdf,txt,csv,json";

    public int PresignExpireSeconds { get; set; } = 900;

    public string? S3EndpointUrl { get; set; }

    public string? S3AccessKey { get; set; }

    public string? S3SecretKey { get; set; }

    public string? S3Bucket { get; set; }

    public string S3Region { get; set; } = "us-east-1";

    public bool S3ForcePathStyle { get; set; } = true;

    public long MaxSizeBytes() => Math.Max(1, MaxSizeMb) * 1024L * 1024L;

    public HashSet<string> AllowedExtSet()
    {
        return AllowedExtensions
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => x.TrimStart('.').ToLowerInvariant())
            .Where(x => x.Length > 0)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
