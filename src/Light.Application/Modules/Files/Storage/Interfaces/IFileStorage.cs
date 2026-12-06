namespace Light.Application.Modules.Files.Storage.Interfaces;

/// <summary>
/// 统一文件存储端口：业务只依赖本接口，不感知 local/s3。
/// </summary>
public interface IFileStorage
{
    Task<StoredObject> SaveAsync(
        string objectKey,
        Stream data,
        string contentType,
        string filename,
        CancellationToken cancellationToken = default);

    Task<DirectUploadSession> CreateDirectUploadAsync(
        string objectKey,
        string contentType,
        string filename,
        int expiresIn,
        CancellationToken cancellationToken = default);

    Task<(byte[] Data, StoredObject Meta)> ReadAsync(
        string objectKey,
        CancellationToken cancellationToken = default);

    Task<StoredObject> HeadAsync(
        string objectKey,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        string objectKey,
        CancellationToken cancellationToken = default);
}
