using Ebanking.BuildingBlocks.Application.Messaging;
using Ebanking.SharedKernel.Abstractions;
namespace Ebanking.Customer.Application;
public sealed record CreateCustomerCommand(string Payload) : ICommand<Guid>;
public sealed record GetCustomerQuery(Guid Id) : IQuery<object?>;
public sealed record CustomerChangedIntegrationEvent(Guid AggregateId, string Action) : IntegrationEvent;
