using Ebanking.BuildingBlocks.Application.Messaging;
using Ebanking.SharedKernel.Abstractions;
namespace Ebanking.Fx.Application;
public sealed record CreateFxCommand(string Payload) : ICommand<Guid>;
public sealed record GetFxQuery(Guid Id) : IQuery<object?>;
public sealed record FxChangedIntegrationEvent(Guid AggregateId, string Action) : IntegrationEvent;
