using Ebanking.BuildingBlocks.Application.Messaging;
namespace Ebanking.Statement.Application;
public sealed record CreateStatementCommand(string Payload) : ICommand<Guid>;
public sealed record GetStatementQuery(Guid Id) : IQuery<object?>;
