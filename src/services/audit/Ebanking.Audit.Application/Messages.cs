using Ebanking.BuildingBlocks.Application.Messaging;
using Ebanking.SharedKernel.Abstractions;
namespace Ebanking.Audit.Application;
public sealed record CreateAuditCommand(string Payload) : ICommand<Guid>;
public sealed record GetAuditQuery(Guid Id) : IQuery<object?>;
public sealed record AuditChangedIntegrationEvent(Guid AggregateId, string Action) : IntegrationEvent;
