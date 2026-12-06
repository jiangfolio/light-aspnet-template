namespace Light.Application.Common.Options;

/// <summary>
/// 应用基础配置。
/// </summary>
public sealed class AppOptions
{
    public const string SectionName = "App";

    public string Name { get; set; } = "light-aspnet-template";

    public string Env { get; set; } = "development";

    public bool Debug { get; set; } = true;

    /// <summary>逗号分隔的 CORS 源。</summary>
    public string CorsOrigins { get; set; } = "http://localhost:5173,http://127.0.0.1:5173";

    public string[] GetCorsOriginList()
    {
        // 1. 按逗号拆分并去空白
        // 2. 过滤空项
        return CorsOrigins
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToArray();
    }
}
