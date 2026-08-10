using Ebanking.BuildingBlocks.Application.Messaging;
namespace Ebanking.Payment.Application;
public sealed record CreatePaymentCommand(string Payload) : ICommand<Guid>;
public sealed record GetPaymentQuery(Guid Id) : IQuery<object?>;
