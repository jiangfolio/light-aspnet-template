using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Light.Application.Modules.Files.Storage;
using Light.Application.Modules.Files.Storage.Interfaces;
using Light.Application.Modules.Files.Storage.Options;

namespace Light.Infrastructure.Modules.Files.Storage.S3;

/// <summary>
/// S3 / MinIO 兼容存储；支持预签名直传，字节可不经应用服务器。
/// </summary>
public sealed class S3FileStorage : IFileStorage, IAsyncDisposable
{
    private readonly string _bucket;
    private readonly IAmazonS3 _client;
    private readonly bool _ownsClient;

    public S3FileStorage(StorageOptions options, IAmazonS3? client = null)
    {
        // 1. 校验 bucket
        // 2. 构建或注入 S3 客户端（支持自定义 Endpoint / path-style）
        var bucket = (options.S3Bucket ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(bucket))
        {
            throw new StorageConfigException("S3 bucket 未配置");
        }

        _bucket = bucket;
        if (client is not null)
        {
            _client = client;
            _ownsClient = false;
            return;
        }

        var config = new AmazonS3Config
        {
            RegionEndpoint = RegionEndpoint.GetBySystemName(
                string.IsNullOrWhiteSpace(options.S3Region) ? "us-east-1" : options.S3Region),
            ForcePathStyle = options.S3ForcePathStyle,
        };

        if (!string.IsNullOrWhiteSpace(options.S3EndpointUrl))
        {
            config.ServiceURL = options.S3EndpointUrl.Trim();
            config.ForcePathStyle = true;
        }

        if (!string.IsNullOrWhiteSpace(options.S3AccessKey) && !string.IsNullOrWhiteSpace(options.S3SecretKey))
        {
            var credentials = new BasicAWSCredentials(options.S3AccessKey, options.S3SecretKey);
            _client = new AmazonS3Client(credentials, config);
        }
        else
        {
            _client = new AmazonS3Client(config);
        }

        _ownsClient = true;
    }

    public async Task<StoredObject> SaveAsync(
        string objectKey,
        Stream data,
        string contentType,
        string filename,
        CancellationToken cancellationToken = default)
    {
        var key = ObjectKeyUtil.AssertSafeObjectKey(objectKey);
        await using var ms = new MemoryStream();
        await data.CopyToAsync(ms, cancellationToken);
        var bytes = ms.ToArray();

        var request = new PutObjectRequest
        {
            BucketName = _bucket,
            Key = key,
            InputStream = new MemoryStream(bytes),
            ContentType = contentType,
            AutoCloseStream = true,
        };
        request.Metadata["filename"] = filename;
        request.Metadata["content_type"] = contentType;

        await _client.PutObjectAsync(request, cancellationToken);
        return new StoredObject
        {
            ObjectKey = key,
            Filename = filename,
            ContentType = contentType,
            Size = bytes.Length,
        };
    }

    public async Task<DirectUploadSession> CreateDirectUploadAsync(
        string objectKey,
        string contentType,
        string filename,
        int expiresIn,
        CancellationToken cancellationToken = default)
    {
        // 1. 签名 put_object（含 ContentType 与元数据）
        // 2. 返回绝对 upload_url，direct=True 表示不经应用转发
        var key = ObjectKeyUtil.AssertSafeObjectKey(objectKey);
        var request = new GetPreSignedUrlRequest
        {
            BucketName = _bucket,
            Key = key,
            Verb = HttpVerb.PUT,
            Expires = DateTime.UtcNow.AddSeconds(expiresIn),
            ContentType = contentType,
        };
        request.Metadata.Add("filename", filename);
        request.Metadata.Add("content_type", contentType);

        var url = await _client.GetPreSignedURLAsync(request);
        return new DirectUploadSession
        {
            ObjectKey = key,
            UploadUrl = url,
            UploadMethod = "PUT",
            UploadHeaders = new Dictionary<string, string>
            {
                ["Content-Type"] = contentType,
                ["x-amz-meta-filename"] = filename,
                ["x-amz-meta-content_type"] = contentType,
            },
            ExpiresIn = expiresIn,
            Direct = true,
        };
    }

    public async Task<(byte[] Data, StoredObject Meta)> ReadAsync(
        string objectKey,
        CancellationToken cancellationToken = default)
    {
        var key = ObjectKeyUtil.AssertSafeObjectKey(objectKey);
        try
        {
            using var resp = await _client.GetObjectAsync(_bucket, key, cancellationToken);
            await using var ms = new MemoryStream();
            await resp.ResponseStream.CopyToAsync(ms, cancellationToken);
            var body = ms.ToArray();
            var filename = resp.Metadata["filename"] ?? key.Split('/').Last();
            var contentType = resp.Metadata["content_type"]
                              ?? resp.Headers.ContentType
                              ?? "application/octet-stream";
            var size = resp.ContentLength > 0 ? resp.ContentLength : body.Length;
            return (body, new StoredObject
            {
                ObjectKey = key,
                Filename = filename,
                ContentType = contentType,
                Size = size,
            });
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound
                                           || ex.ErrorCode is "NoSuchKey" or "NotFound" or "404")
        {
            throw new StorageNotFoundException();
        }
    }

    public async Task<StoredObject> HeadAsync(
        string objectKey,
        CancellationToken cancellationToken = default)
    {
        var key = ObjectKeyUtil.AssertSafeObjectKey(objectKey);
        try
        {
            var resp = await _client.GetObjectMetadataAsync(_bucket, key, cancellationToken);
            var filename = resp.Metadata["filename"] ?? key.Split('/').Last();
            var contentType = resp.Metadata["content_type"]
                              ?? resp.Headers.ContentType
                              ?? "application/octet-stream";
            return new StoredObject
            {
                ObjectKey = key,
                Filename = filename,
                ContentType = contentType,
                Size = resp.ContentLength,
            };
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound
                                           || ex.ErrorCode is "NoSuchKey" or "NotFound" or "404")
        {
            throw new StorageNotFoundException();
        }
    }

    public async Task DeleteAsync(string objectKey, CancellationToken cancellationToken = default)
    {
        var key = ObjectKeyUtil.AssertSafeObjectKey(objectKey);
        await _client.DeleteObjectAsync(_bucket, key, cancellationToken);
    }

    public ValueTask DisposeAsync()
    {
        if (_ownsClient)
        {
            _client.Dispose();
        }

        return ValueTask.CompletedTask;
    }
}
