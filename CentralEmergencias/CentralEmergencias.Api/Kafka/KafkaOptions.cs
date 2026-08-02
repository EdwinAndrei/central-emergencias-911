namespace CentralEmergencias.Api.Kafka;

public sealed class KafkaOptions
{
    public const string SectionName = "Kafka";

    public string BootstrapServers { get; set; } = string.Empty;

    public string TopicEmergencias { get; set; } = "emergencias";
}