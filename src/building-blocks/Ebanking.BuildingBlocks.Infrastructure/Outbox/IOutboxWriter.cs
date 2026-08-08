using Ebanking.SharedKernel.Abstractions;

namespace Ebanking.BuildingBlocks.Infrastructure.Outbox;

public interface IOutboxWriter
{
    Task AddAsync(IIntegrationEvent @event, string topic, CancellationToken cancellationToken = default);
}
