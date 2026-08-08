using Ebanking.BuildingBlocks.Application.Messaging;
using Ebanking.SharedKernel.Abstractions;
namespace Ebanking.Loan.Application;
public sealed record CreateLoanCommand(string Payload) : ICommand<Guid>;
public sealed record GetLoanQuery(Guid Id) : IQuery<object?>;
public sealed record LoanChangedIntegrationEvent(Guid AggregateId, string Action) : IntegrationEvent;
