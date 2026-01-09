using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Notifications.Application.Commands.DeleteNotification;

public sealed record DeleteNotificationCommand(Guid NotificationId) : ICommand<Result>;
