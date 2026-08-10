using Ebanking.BuildingBlocks.Application.Messaging;
namespace Ebanking.Fx.Application;
public sealed record CreateFxCommand(string Payload) : ICommand<Guid>;
public sealed record GetFxQuery(Guid Id) : IQuery<object?>;
