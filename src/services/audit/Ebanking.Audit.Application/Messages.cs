using Ebanking.BuildingBlocks.Application.Messaging;
namespace Ebanking.Audit.Application;
public sealed record CreateAuditCommand(string Payload) : ICommand<Guid>;
public sealed record GetAuditQuery(Guid Id) : IQuery<object?>;
