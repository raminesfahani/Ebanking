using Ebanking.BuildingBlocks.Application.Messaging;
namespace Ebanking.Customer.Application;
public sealed record CreateCustomerCommand(string Payload) : ICommand<Guid>;
public sealed record GetCustomerQuery(Guid Id) : IQuery<object?>;
