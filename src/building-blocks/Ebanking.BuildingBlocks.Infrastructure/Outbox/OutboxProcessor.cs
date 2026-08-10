using System.Text.Json;
using Ebanking.BuildingBlocks.EventBus.Abstractions;
using Ebanking.SharedKernel.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ebanking.BuildingBlocks.Infrastructure.Outbox;

public sealed class OutboxProcessor<TDbContext> : BackgroundService where TDbContext : DbContext
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxProcessor<TDbContext>> _logger;

    public OutboxProcessor(IServiceScopeFactory scopeFactory, ILogger<OutboxProcessor<TDbContext>> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<TDbContext>();
                await OutboxSchema.EnsureAsync(db, stoppingToken);
                var publisher = scope.ServiceProvider.GetRequiredService<IEventPublisher>();
                var set = db.Set<OutboxMessage>();
                var pending = await set.Where(x => x.ProcessedOn == null)
                    .OrderBy(x => x.OccurredOn)
                    .Take(50)
                    .ToListAsync(stoppingToken);

                foreach (var message in pending)
                {
                    try
                    {
                        var type = Type.GetType(message.Type) ?? AppDomain.CurrentDomain.GetAssemblies()
                            .SelectMany(a => a.GetTypes())
                            .FirstOrDefault(t => t.FullName == message.Type || t.Name == message.Type);

                        if (type is null)
                        {
                            message.Error = $"Unknown type {message.Type}";
                            message.ProcessedOn = DateTimeOffset.UtcNow;
                            continue;
                        }

                        var evt = (IIntegrationEvent?)JsonSerializer.Deserialize(message.Content, type);
                        if (evt is null) continue;
                        await publisher.PublishAsync(evt, message.Topic, stoppingToken);
                        message.ProcessedOn = DateTimeOffset.UtcNow;
                        message.Error = null;
                    }
                    catch (Exception ex)
                    {
                        message.Error = ex.Message;
                        _logger.LogError(ex, "Failed processing outbox {Id}", message.Id);
                    }
                }

                if (pending.Count > 0)
                    await db.SaveChangesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Outbox processor loop failed");
            }

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }
}
