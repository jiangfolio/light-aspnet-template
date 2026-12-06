using Light.Application.Modules.Files.Storage;
using Light.Application.Modules.Files.Storage.Interfaces;
using Light.Application.Modules.Files.Storage.Options;
using Light.Application.Modules.Files.Upload.Dtos;
using Light.Domain.Common.Constants;
using Light.Domain.Common.Exceptions;
using Microsoft.Extensions.Options;

namespace Light.Application.Modules.Files.Upload.Services;

/// <summary>
/// 文件上传业务：校验 + 调用统一 IFileStorage。
/// </summary>
public sealed class FileUploadService
{
    public const string DownloadPath = "/api/v1/files/download";

    private readonly IFileStorage _storage;
    private readonly StorageOptions _options;

    public FileUploadService(IFileStorage storage, IOptions<StorageOptions> options)
    {
        _storage = storage;
        _options = options.Value;
    }

    /// <summary>
    /// 站内元信息转为出站契约（含统一 url）。
    /// </summary>
    public static FileInfoData ToFileInfo(StoredObject meta)
    {
        // 1. size 转为数字字符串
        // 2. url 始终指向本服务 download，前端无感驱动切换
        return new FileInfoData
        {
            ObjectKey = meta.ObjectKey,
            Filename = meta.Filename,
            ContentType = meta.ContentType,
            Size = meta.Size.ToString(),
            Url = $"{DownloadPath}?object_key={Uri.EscapeDataString(meta.ObjectKey)}",
        };
    }

    /// <summary>
    /// 中转上传（multipart）。
    /// </summary>
    public async Task<FileInfoData> UploadAsync(
        string filename,
        string? contentType,
        Stream data,
        long? knownLength = null,
        CancellationToken cancellationToken = default)
    {
        // 1. 读入内存并校验大小 / 扩展名（模板场景文件较小）
        // 2. 生成 object_key 并写入存储
        // 3. 组装出站 info
        await using var ms = new MemoryStream();
        await data.CopyToAsync(ms, cancellationToken);
        var bytes = ms.ToArray();
        if (bytes.Length == 0)
        {
            throw new BizException(BizCodes.FileInvalid, "空文件");
        }

        var safeName = ValidateFilenameAndSize(filename, bytes.Length);
        var objectKey = ObjectKeyUtil.BuildObjectKey(safeName);
        var mime = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType.Trim();

        try
        {
            await using var stream = new MemoryStream(bytes);
            var meta = await _storage.SaveAsync(objectKey, stream, mime, safeName, cancellationToken);
            return ToFileInfo(meta);
        }
        catch (StorageException ex)
        {
            throw new BizException(BizCodes.FileInvalid, string.IsNullOrWhiteSpace(ex.Message) ? "上传失败" : ex.Message);
        }
    }

    /// <summary>
    /// 申请直传：S3 返回预签名 URL；local 返回同源 PUT 路径。
    /// </summary>
    public async Task<PrepareUploadData> PrepareAsync(
        PrepareUploadBody body,
        CancellationToken cancellationToken = default)
    {
        // 1. 校验声明 size / 扩展名
        // 2. 生成 object_key
        // 3. 向存储后端要直传会话
        var declared = ParseSize(body.Size);
        var safeName = ValidateFilenameAndSize(body.Filename, declared);
        var mime = string.IsNullOrWhiteSpace(body.ContentType)
            ? "application/octet-stream"
            : body.ContentType.Trim();
        var objectKey = ObjectKeyUtil.BuildObjectKey(safeName);
        var expiresIn = Math.Max(60, _options.PresignExpireSeconds);

        try
        {
            var session = await _storage.CreateDirectUploadAsync(
                objectKey,
                mime,
                safeName,
                expiresIn,
                cancellationToken);

            return new PrepareUploadData
            {
                ObjectKey = session.ObjectKey,
                Filename = safeName,
                ContentType = mime,
                Size = declared.ToString(),
                UploadMethod = session.UploadMethod,
                UploadUrl = session.UploadUrl,
                UploadHeaders = session.UploadHeaders,
                ExpiresIn = session.ExpiresIn.ToString(),
                Direct = session.Direct,
                Url = $"{DownloadPath}?object_key={Uri.EscapeDataString(session.ObjectKey)}",
            };
        }
        catch (StorageException ex)
        {
            throw new BizException(
                BizCodes.FileInvalid,
                string.IsNullOrWhiteSpace(ex.Message) ? "无法创建直传会话" : ex.Message);
        }
    }

    /// <summary>
    /// 直传完成后确认对象已存在。
    /// </summary>
    public Task<FileInfoData> CompleteAsync(string objectKey, CancellationToken cancellationToken = default)
    {
        return GetMetaAsync(objectKey, cancellationToken);
    }

    /// <summary>
    /// 本地直传 PUT 落盘（S3 直传不会走此路径）。
    /// </summary>
    public async Task<FileInfoData> SaveDirectBytesAsync(
        string objectKey,
        string filename,
        string? contentType,
        Stream data,
        CancellationToken cancellationToken = default)
    {
        // 1. 校验 key 与内容
        // 2. 写入 local 存储
        await using var ms = new MemoryStream();
        await data.CopyToAsync(ms, cancellationToken);
        var bytes = ms.ToArray();
        if (bytes.Length == 0)
        {
            throw new BizException(BizCodes.FileInvalid, "空文件");
        }

        var safeName = ValidateFilenameAndSize(string.IsNullOrWhiteSpace(filename) ? "file" : filename, bytes.Length);
        var mime = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType.Trim();

        try
        {
            var key = ObjectKeyUtil.AssertSafeObjectKey(objectKey);
            await using var stream = new MemoryStream(bytes);
            var meta = await _storage.SaveAsync(key, stream, mime, safeName, cancellationToken);
            return ToFileInfo(meta);
        }
        catch (StorageException ex)
        {
            throw new BizException(
                BizCodes.FileInvalid,
                string.IsNullOrWhiteSpace(ex.Message) ? "直传写入失败" : ex.Message);
        }
    }

    public async Task<FileInfoData> GetMetaAsync(string objectKey, CancellationToken cancellationToken = default)
    {
        try
        {
            var key = ObjectKeyUtil.AssertSafeObjectKey(objectKey);
            var meta = await _storage.HeadAsync(key, cancellationToken);
            return ToFileInfo(meta);
        }
        catch (StorageNotFoundException)
        {
            throw new BizException(BizCodes.FileNotFound, "文件不存在");
        }
        catch (StorageException ex)
        {
            throw new BizException(
                BizCodes.FileInvalid,
                string.IsNullOrWhiteSpace(ex.Message) ? "非法 object_key" : ex.Message);
        }
    }

    public async Task<(byte[] Data, StoredObject Meta)> DownloadAsync(
        string objectKey,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var key = ObjectKeyUtil.AssertSafeObjectKey(objectKey);
            return await _storage.ReadAsync(key, cancellationToken);
        }
        catch (StorageNotFoundException)
        {
            throw new BizException(BizCodes.FileNotFound, "文件不存在");
        }
        catch (StorageException ex)
        {
            throw new BizException(
                BizCodes.FileInvalid,
                string.IsNullOrWhiteSpace(ex.Message) ? "非法 object_key" : ex.Message);
        }
    }

    public async Task DeleteAsync(string objectKey, CancellationToken cancellationToken = default)
    {
        try
        {
            var key = ObjectKeyUtil.AssertSafeObjectKey(objectKey);
            await _storage.HeadAsync(key, cancellationToken);
            await _storage.DeleteAsync(key, cancellationToken);
        }
        catch (StorageNotFoundException)
        {
            throw new BizException(BizCodes.FileNotFound, "文件不存在");
        }
        catch (StorageException ex)
        {
            throw new BizException(
                BizCodes.FileInvalid,
                string.IsNullOrWhiteSpace(ex.Message) ? "非法 object_key" : ex.Message);
        }
    }

    private static long ParseSize(string size)
    {
        var raw = (size ?? string.Empty).Trim();
        if (raw.Length == 0 || !raw.All(char.IsDigit))
        {
            throw new BizException(BizCodes.FileInvalid, "size 必须是数字字符串");
        }

        return long.Parse(raw);
    }

    private string ValidateFilenameAndSize(string filename, long size)
    {
        // 1. 大小 > 0 且不超过上限
        // 2. 扩展名白名单
        // 3. 重写文件名
        if (size <= 0)
        {
            throw new BizException(BizCodes.FileInvalid, "空文件");
        }

        if (size > _options.MaxSizeBytes())
        {
            throw new BizException(BizCodes.FileTooLarge, "文件过大");
        }

        var safeName = ObjectKeyUtil.SanitizeFilename(filename);
        var ext = Path.GetExtension(safeName).TrimStart('.').ToLowerInvariant();
        var allowed = _options.AllowedExtSet();
        if (string.IsNullOrEmpty(ext) || !allowed.Contains(ext))
        {
            throw new BizException(BizCodes.FileInvalid, "不支持的文件类型");
        }

        return safeName;
    }
}
