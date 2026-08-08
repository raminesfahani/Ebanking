using Ebanking.BuildingBlocks.Application.Messaging;
using Ebanking.SharedKernel.Abstractions;
namespace Ebanking.Account.Application;
public sealed record CreateAccountCommand(string Payload) : ICommand<Guid>;
public sealed record GetAccountQuery(Guid Id) : IQuery<object?>;
public sealed record AccountChangedIntegrationEvent(Guid AggregateId, string Action) : IntegrationEvent;
