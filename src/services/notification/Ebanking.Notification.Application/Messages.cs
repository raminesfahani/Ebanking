using Ebanking.BuildingBlocks.Application.Messaging;
namespace Ebanking.Notification.Application;
public sealed record CreateNotificationCommand(string Payload) : ICommand<Guid>;
public sealed record GetNotificationQuery(Guid Id) : IQuery<object?>;
