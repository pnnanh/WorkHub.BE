using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Notifications.Application.Commands.MarkAsRead;

public sealed record MarkAsReadCommand(Guid NotificationId) : ICommand<Result>;
