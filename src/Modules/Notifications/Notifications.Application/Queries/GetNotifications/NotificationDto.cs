using SharedKernel.Domain.Enums;

namespace Notifications.Application.Queries.GetNotifications;

public sealed record NotificationDto(
    Guid Id,
    NotificationType Type,
    NotificationPriority Priority,
    string Title,
    string Message,
    string? Data,
    string? RelatedEntityType,
    Guid? RelatedEntityId,
    bool IsRead,
    DateTime? ReadAt,
    DateTime CreatedAt,
    DateTime? ExpiresAt);
