namespace Light.Application.Modules.Messaging.Options;

/// <summary>
/// 消息队列预留配置（暂未接入客户端）。
/// </summary>
public sealed class MqOptions
{
    public const string SectionName = "Mq";

    public string? Url { get; set; }
}
