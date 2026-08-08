using Ebanking.BuildingBlocks.Application.Messaging;
using Ebanking.SharedKernel.Abstractions;
namespace Ebanking.Ledger.Application;
public sealed record CreateLedgerCommand(string Payload) : ICommand<Guid>;
public sealed record GetLedgerQuery(Guid Id) : IQuery<object?>;
public sealed record LedgerChangedIntegrationEvent(Guid AggregateId, string Action) : IntegrationEvent;
