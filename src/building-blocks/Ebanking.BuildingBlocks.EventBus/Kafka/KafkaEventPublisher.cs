using System.Text.Json;
using Confluent.Kafka;
using Ebanking.BuildingBlocks.EventBus.Abstractions;
using Ebanking.SharedKernel.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ebanking.BuildingBlocks.EventBus.Kafka;

public sealed class KafkaEventPublisher : IEventPublisher, IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaEventPublisher> _logger;
    private readonly bool _enabled;

    public KafkaEventPublisher(IOptions<KafkaOptions> options, ILogger<KafkaEventPublisher> logger)
    {
        _logger = logger;
        _enabled = options.Value.Enabled;
        var config = new ProducerConfig { BootstrapServers = options.Value.BootstrapServers, Acks = Acks.All };
        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    public async Task PublishAsync<T>(T @event, string topic, CancellationToken cancellationToken = default) where T : IIntegrationEvent
    {
        var payload = JsonSerializer.Serialize(@event, @event.GetType());
        if (!_enabled)
        {
            _logger.LogInformation("Kafka disabled. Skipping publish {EventType} to {Topic}", @event.EventType, topic);
            return;
        }

        var message = new Message<string, string>
        {
            Key = @event.EventId.ToString(),
            Value = payload,
            Headers = new Headers
            {
                { "event-type", System.Text.Encoding.UTF8.GetBytes(@event.EventType) },
                { "event-version", System.Text.Encoding.UTF8.GetBytes(@event.Version.ToString()) }
            }
        };

        var result = await _producer.ProduceAsync(topic, message, cancellationToken);
        _logger.LogInformation("Published {EventType} to {Topic} offset {Offset}", @event.EventType, topic, result.Offset);
    }

    public void Dispose() => _producer.Dispose();
}
