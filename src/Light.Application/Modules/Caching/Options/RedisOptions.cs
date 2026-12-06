namespace Light.Application.Modules.Caching.Options;

/// <summary>
/// Redis 预留配置（暂未接入客户端）。
/// </summary>
public sealed class RedisOptions
{
    public const string SectionName = "Redis";

    public string? Url { get; set; }
}
