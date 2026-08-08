using Ebanking.BuildingBlocks.Application.Messaging;
using Ebanking.SharedKernel.Abstractions;
namespace Ebanking.Notification.Application;
public sealed record CreateNotificationCommand(string Payload) : ICommand<Guid>;
public sealed record GetNotificationQuery(Guid Id) : IQuery<object?>;
public sealed record NotificationChangedIntegrationEvent(Guid AggregateId, string Action) : IntegrationEvent;
