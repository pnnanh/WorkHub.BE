using System;
using SharedKernel.Domain.Enums;

namespace Notifications.API.Requests;

public sealed record SendNotificationRequest(
    Guid UserId,
    NotificationType Type,
    string Title,
    string Message,
    string? Data,
    string? RelatedEntityType,
    Guid? RelatedEntityId);
