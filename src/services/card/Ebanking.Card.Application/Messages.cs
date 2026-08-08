using Ebanking.BuildingBlocks.Application.Messaging;
using Ebanking.SharedKernel.Abstractions;
namespace Ebanking.Card.Application;
public sealed record CreateCardCommand(string Payload) : ICommand<Guid>;
public sealed record GetCardQuery(Guid Id) : IQuery<object?>;
public sealed record CardChangedIntegrationEvent(Guid AggregateId, string Action) : IntegrationEvent;
