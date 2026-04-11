using BuildingBlocks.Domain;
using SharedKernel.Domain.Enums;

namespace Notifications.Domain.Events;

public sealed record NotificationCreatedDomainEvent(
    Guid NotificationId,
    Guid UserId,
    NotificationType Type,
    string Title,
    string Message,
    NotificationPriority Priority) : DomainEvent;

public sealed record NotificationReadDomainEvent(
    Guid NotificationId,
    Guid UserId) : DomainEvent;

public sealed record NotificationDeletedDomainEvent(
    Guid NotificationId,
    Guid UserId) : DomainEvent;

public sealed record AllNotificationsReadDomainEvent(
    Guid UserId) : DomainEvent;

public sealed record NotificationsClearedDomainEvent(
    Guid UserId,
    int DeletedCount) : DomainEvent;
