using Ebanking.BuildingBlocks.Application.Messaging;
namespace Ebanking.Card.Application;
public sealed record CreateCardCommand(string Payload) : ICommand<Guid>;
public sealed record GetCardQuery(Guid Id) : IQuery<object?>;
