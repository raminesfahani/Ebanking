using Ebanking.BuildingBlocks.Application.Messaging;
using Ebanking.SharedKernel.Abstractions;
namespace Ebanking.Payment.Application;
public sealed record CreatePaymentCommand(string Payload) : ICommand<Guid>;
public sealed record GetPaymentQuery(Guid Id) : IQuery<object?>;
public sealed record PaymentChangedIntegrationEvent(Guid AggregateId, string Action) : IntegrationEvent;
