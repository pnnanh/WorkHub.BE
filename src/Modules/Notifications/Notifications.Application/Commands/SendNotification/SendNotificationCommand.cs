using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Commands.SendNotification;

public sealed record SendNotificationCommand(
    Guid UserId,
    NotificationType Type,
    string Title,
    string Message,
    string? Data,
    string? RelatedEntityType,
    Guid? RelatedEntityId) : ICommand<Result<Guid>>;
