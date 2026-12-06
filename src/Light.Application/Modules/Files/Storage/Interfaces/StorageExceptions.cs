namespace Light.Application.Modules.Files.Storage.Interfaces;

/// <summary>存储层通用错误。</summary>
public class StorageException : Exception
{
    public StorageException(string message) : base(message)
    {
    }

    public StorageException(string message, Exception inner) : base(message, inner)
    {
    }
}

/// <summary>对象不存在。</summary>
public sealed class StorageNotFoundException : StorageException
{
    public StorageNotFoundException(string message = "对象不存在") : base(message)
    {
    }
}

/// <summary>存储配置错误。</summary>
public sealed class StorageConfigException : StorageException
{
    public StorageConfigException(string message) : base(message)
    {
    }
}
