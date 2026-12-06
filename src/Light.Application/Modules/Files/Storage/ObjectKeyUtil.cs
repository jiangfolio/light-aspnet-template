using System.Text.RegularExpressions;
using Light.Application.Modules.Files.Storage.Interfaces;

namespace Light.Application.Modules.Files.Storage;

/// <summary>
/// 对象键生成与校验。
/// </summary>
public static partial class ObjectKeyUtil
{
    [GeneratedRegex(@"^[a-zA-Z0-9][a-zA-Z0-9/._-]*$")]
    private static partial Regex KeyRegex();

    [GeneratedRegex(@"[^a-zA-Z0-9._-]+")]
    private static partial Regex UnsafeNameRegex();

    [GeneratedRegex(@"^\.[a-zA-Z0-9]{1,16}$")]
    private static partial Regex ExtRegex();

    /// <summary>
    /// 按日期前缀 + uuid 生成对象键，避免用户路径落盘。
    /// </summary>
    public static string BuildObjectKey(string filename)
    {
        // 1. 提取安全扩展名
        // 2. 用 UTC 日期分目录
        // 3. uuid 作为主体，杜绝碰撞与穿越
        var ext = Path.GetExtension(filename).ToLowerInvariant();
        if (!string.IsNullOrEmpty(ext) && !ExtRegex().IsMatch(ext))
        {
            ext = string.Empty;
        }

        var day = DateTime.UtcNow.ToString("yyyy/MM/dd");
        return $"{day}/{Guid.NewGuid():N}{ext}";
    }

    /// <summary>
    /// 重写原始文件名为安全名。
    /// </summary>
    public static string SanitizeFilename(string filename)
    {
        // 1. 只取 basename
        // 2. 替换危险字符
        // 3. 空名回落为 file
        var name = Path.GetFileName(filename.Replace('\\', '/')).Trim();
        name = UnsafeNameRegex().Replace(name, "_").Trim('.', '_');
        if (string.IsNullOrEmpty(name))
        {
            return "file";
        }

        return name.Length > 180 ? name[..180] : name;
    }

    /// <summary>
    /// 校验 object_key，禁止穿越与绝对路径。
    /// </summary>
    public static string AssertSafeObjectKey(string objectKey)
    {
        // 1. 非空且匹配白名单
        // 2. 禁止 .. 与绝对路径特征
        var key = (objectKey ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(key) || !KeyRegex().IsMatch(key))
        {
            throw new StorageException("非法 object_key");
        }

        if (key.Split('/').Contains(".."))
        {
            throw new StorageException("非法 object_key");
        }

        return key;
    }
}
