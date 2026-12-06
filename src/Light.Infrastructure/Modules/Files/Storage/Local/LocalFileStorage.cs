using System.Text;
using System.Text.Json;
using Light.Application.Modules.Files.Storage;
using Light.Application.Modules.Files.Storage.Interfaces;

namespace Light.Infrastructure.Modules.Files.Storage.Local;

/// <summary>
/// 本地磁盘存储；元数据写 sidecar `.meta.json`。
/// </summary>
public sealed class LocalFileStorage : IFileStorage
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = false,
    };

    private readonly string _root;

    public LocalFileStorage(string root)
    {
        _root = Path.GetFullPath(root);
        Directory.CreateDirectory(_root);
    }

    public async Task<StoredObject> SaveAsync(
        string objectKey,
        Stream data,
        string contentType,
        string filename,
        CancellationToken cancellationToken = default)
    {
        // 1. 解析安全路径并建目录
        // 2. 落盘二进制
        // 3. 写 sidecar 元数据
        var path = ResolvePath(objectKey);
        Directory.CreateDirectory(path.DirectoryName!);

        await using (var fs = File.Create(path.FullName))
        {
            await data.CopyToAsync(fs, cancellationToken);
        }

        var size = new FileInfo(path.FullName).Length;
        var meta = new StoredObject
        {
            ObjectKey = objectKey,
            Filename = filename,
            ContentType = contentType,
            Size = size,
        };

        var metaJson = JsonSerializer.Serialize(
            new
            {
                object_key = meta.ObjectKey,
                filename = meta.Filename,
                content_type = meta.ContentType,
                size = meta.Size,
            },
            JsonOptions);
        await File.WriteAllTextAsync(MetaPath(path).FullName, metaJson, Encoding.UTF8, cancellationToken);
        return meta;
    }

    public Task<DirectUploadSession> CreateDirectUploadAsync(
        string objectKey,
        string contentType,
        string filename,
        int expiresIn,
        CancellationToken cancellationToken = default)
    {
        // 本地直传：指向本服务 PUT /files/direct（仍同源，字段与 S3 一致）
        var key = ObjectKeyUtil.AssertSafeObjectKey(objectKey);
        var session = new DirectUploadSession
        {
            ObjectKey = key,
            UploadUrl = $"/api/v1/files/direct?object_key={Uri.EscapeDataString(key)}",
            UploadMethod = "PUT",
            UploadHeaders = new Dictionary<string, string>
            {
                ["Content-Type"] = contentType,
                ["X-Filename"] = filename,
            },
            ExpiresIn = expiresIn,
            Direct = false,
        };
        return Task.FromResult(session);
    }

    public async Task<(byte[] Data, StoredObject Meta)> ReadAsync(
        string objectKey,
        CancellationToken cancellationToken = default)
    {
        // 1. 定位路径
        // 2. 读元数据与内容
        var path = ResolvePath(objectKey);
        if (!path.Exists)
        {
            throw new StorageNotFoundException();
        }

        var meta = await LoadMetaAsync(path, objectKey, cancellationToken);
        var bytes = await File.ReadAllBytesAsync(path.FullName, cancellationToken);
        return (bytes, meta);
    }

    public async Task<StoredObject> HeadAsync(
        string objectKey,
        CancellationToken cancellationToken = default)
    {
        var path = ResolvePath(objectKey);
        if (!path.Exists)
        {
            throw new StorageNotFoundException();
        }

        return await LoadMetaAsync(path, objectKey, cancellationToken);
    }

    public Task DeleteAsync(string objectKey, CancellationToken cancellationToken = default)
    {
        var path = ResolvePath(objectKey);
        var meta = MetaPath(path);
        if (path.Exists)
        {
            path.Delete();
        }

        if (meta.Exists)
        {
            meta.Delete();
        }

        return Task.CompletedTask;
    }

    private FileInfo ResolvePath(string objectKey)
    {
        var key = ObjectKeyUtil.AssertSafeObjectKey(objectKey);
        var full = Path.GetFullPath(Path.Combine(_root, key));
        if (!full.StartsWith(_root, StringComparison.Ordinal))
        {
            throw new StorageNotFoundException();
        }

        return new FileInfo(full);
    }

    private static FileInfo MetaPath(FileInfo dataPath)
    {
        return new FileInfo(dataPath.FullName + ".meta.json");
    }

    private static async Task<StoredObject> LoadMetaAsync(
        FileInfo path,
        string objectKey,
        CancellationToken cancellationToken)
    {
        var metaFile = MetaPath(path);
        if (metaFile.Exists)
        {
            await using var stream = File.OpenRead(metaFile.FullName);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var root = doc.RootElement;
            return new StoredObject
            {
                ObjectKey = root.TryGetProperty("object_key", out var k) ? k.GetString() ?? objectKey : objectKey,
                Filename = root.TryGetProperty("filename", out var f) ? f.GetString() ?? path.Name : path.Name,
                ContentType = root.TryGetProperty("content_type", out var c)
                    ? c.GetString() ?? "application/octet-stream"
                    : "application/octet-stream",
                Size = root.TryGetProperty("size", out var s) && s.TryGetInt64(out var size)
                    ? size
                    : path.Length,
            };
        }

        return new StoredObject
        {
            ObjectKey = objectKey,
            Filename = path.Name,
            ContentType = "application/octet-stream",
            Size = path.Length,
        };
    }
}
