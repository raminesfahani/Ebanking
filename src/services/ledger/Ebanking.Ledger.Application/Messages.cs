using Ebanking.BuildingBlocks.Application.Messaging;
namespace Ebanking.Ledger.Application;
public sealed record CreateLedgerCommand(string Payload) : ICommand<Guid>;
public sealed record GetLedgerQuery(Guid Id) : IQuery<object?>;
