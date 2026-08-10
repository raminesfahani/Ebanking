using Ebanking.BuildingBlocks.Application.Messaging;
namespace Ebanking.Loan.Application;
public sealed record CreateLoanCommand(string Payload) : ICommand<Guid>;
public sealed record GetLoanQuery(Guid Id) : IQuery<object?>;
