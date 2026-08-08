using Ebanking.BuildingBlocks.Application.Messaging;
using Ebanking.SharedKernel.Abstractions;
namespace Ebanking.Statement.Application;
public sealed record CreateStatementCommand(string Payload) : ICommand<Guid>;
public sealed record GetStatementQuery(Guid Id) : IQuery<object?>;
public sealed record StatementChangedIntegrationEvent(Guid AggregateId, string Action) : IntegrationEvent;
