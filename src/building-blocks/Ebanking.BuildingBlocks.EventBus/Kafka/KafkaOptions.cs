namespace Ebanking.BuildingBlocks.EventBus.Kafka;

public sealed class KafkaOptions
{
    public const string SectionName = "Kafka";
    public string BootstrapServers { get; set; } = "localhost:9092";
    public string GroupId { get; set; } = "ebanking";
    public bool Enabled { get; set; } = true;
}
