using Ebanking.BuildingBlocks.Application.Messaging;
using Ebanking.SharedKernel.Abstractions;
namespace Ebanking.Fraud.Application;
public sealed record CreateFraudCommand(string Payload) : ICommand<Guid>;
public sealed record GetFraudQuery(Guid Id) : IQuery<object?>;
public sealed record FraudChangedIntegrationEvent(Guid AggregateId, string Action) : IntegrationEvent;
