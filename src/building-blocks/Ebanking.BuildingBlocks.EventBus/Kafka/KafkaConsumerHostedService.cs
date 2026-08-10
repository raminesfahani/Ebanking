using System.Text.Json;
using Confluent.Kafka;
using Ebanking.SharedKernel.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ebanking.BuildingBlocks.EventBus.Kafka;

public sealed class KafkaConsumerHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly KafkaOptions _options;
    private readonly ILogger<KafkaConsumerHostedService> _logger;
    private readonly IReadOnlyDictionary<string, Type> _eventTypes;
    private readonly string[] _topics;

    public KafkaConsumerHostedService(
        IServiceScopeFactory scopeFactory,
        IOptions<KafkaOptions> options,
        ILogger<KafkaConsumerHostedService> logger,
        IEnumerable<KafkaSubscription> subscriptions)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
        var list = subscriptions.ToList();
        _topics = list.Select(s => s.Topic).Distinct().ToArray();
        _eventTypes = list.ToDictionary(s => s.EventTypeName, s => s.EventClrType, StringComparer.OrdinalIgnoreCase);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled || _topics.Length == 0)
        {
            _logger.LogInformation("Kafka consumer disabled or no subscriptions.");
            return;
        }

        var config = new ConsumerConfig
        {
            BootstrapServers = _options.BootstrapServers,
            GroupId = _options.GroupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        };

        using var consumer = new ConsumerBuilder<string, string>(config).Build();
        consumer.Subscribe(_topics);
        _logger.LogInformation("Kafka consumer subscribed to {Topics}", string.Join(',', _topics));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var cr = consumer.Consume(TimeSpan.FromMilliseconds(500));
                if (cr is null) continue;

                var eventTypeHeader = cr.Message.Headers.FirstOrDefault(h => h.Key == "event-type");
                var eventTypeName = eventTypeHeader is null
                    ? null
                    : System.Text.Encoding.UTF8.GetString(eventTypeHeader.GetValueBytes());

                if (eventTypeName is null || !_eventTypes.TryGetValue(eventTypeName, out var clrType))
                {
                    consumer.Commit(cr);
                    continue;
                }

                var integrationEvent = (IIntegrationEvent?)JsonSerializer.Deserialize(cr.Message.Value, clrType);
                if (integrationEvent is null)
                {
                    consumer.Commit(cr);
                    continue;
                }

                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var handlerType = typeof(Abstractions.IEventHandler<>).MakeGenericType(clrType);
                    var handler = scope.ServiceProvider.GetService(handlerType);
                    if (handler is not null)
                    {
                        var method = handlerType.GetMethod("HandleAsync")!;
                        await (Task)method.Invoke(handler, [integrationEvent, stoppingToken])!;
                    }

                    consumer.Commit(cr);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Kafka handler error; will retry offset {Offset}", cr.Offset);
                    // Do not commit — seek back so the next Consume retries this message
                    // instead of silently skipping it while the process stays up.
                    consumer.Seek(cr.TopicPartitionOffset);
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                }
            }
            catch (ConsumeException ex)
            {
                _logger.LogError(ex, "Kafka consume error");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Kafka loop error");
            }
        }
    }
}

public sealed record KafkaSubscription(string Topic, string EventTypeName, Type EventClrType);
