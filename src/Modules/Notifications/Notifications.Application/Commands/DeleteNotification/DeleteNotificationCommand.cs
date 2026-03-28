using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Notifications.Application.Commands.DeleteNotification;

public sealed record DeleteNotificationCommand(Guid NotificationId) : ICommand<Result>;
