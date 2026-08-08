using Ebanking.SharedKernel.Abstractions;

namespace Ebanking.BuildingBlocks.EventBus.Abstractions;

public interface IEventPublisher
{
    Task PublishAsync<T>(T @event, string topic, CancellationToken cancellationToken = default) where T : IIntegrationEvent;
}
