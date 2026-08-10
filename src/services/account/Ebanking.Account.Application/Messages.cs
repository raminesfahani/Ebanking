using Ebanking.BuildingBlocks.Application.Messaging;
namespace Ebanking.Account.Application;
public sealed record CreateAccountCommand(string Payload) : ICommand<Guid>;
public sealed record GetAccountQuery(Guid Id) : IQuery<object?>;
