namespace Light.Application.Modules.Files.Storage.Interfaces;

/// <summary>
/// 存储对象元信息（站内模型；出站时 size 再转数字字符串）。
/// </summary>
public sealed class StoredObject
{
    public required string ObjectKey { get; init; }

    public required string Filename { get; init; }

    public required string ContentType { get; init; }

    public required long Size { get; init; }
}
