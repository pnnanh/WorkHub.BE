using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Notifications.Application.Commands.MarkAsRead;

public sealed record MarkAsReadCommand(Guid NotificationId) : ICommand<Result>;
