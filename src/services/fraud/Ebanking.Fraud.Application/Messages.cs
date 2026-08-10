using Ebanking.BuildingBlocks.Application.Messaging;
namespace Ebanking.Fraud.Application;
public sealed record CreateFraudCommand(string Payload) : ICommand<Guid>;
public sealed record GetFraudQuery(Guid Id) : IQuery<object?>;
