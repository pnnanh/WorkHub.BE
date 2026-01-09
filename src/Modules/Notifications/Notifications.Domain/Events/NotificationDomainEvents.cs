using BuildingBlocks.Domain;
using SharedKernel.Domain.Enums;

namespace Notifications.Domain.Events;

public sealed record NotificationCreatedDomainEvent(
    Guid NotificationId,
    Guid UserId,
    NotificationType Type,
    string Title,
    string Message) : DomainEvent;

public sealed record NotificationReadDomainEvent(
    Guid NotificationId,
    Guid UserId) : DomainEvent;

public sealed record NotificationDeletedDomainEvent(
    Guid NotificationId,
    Guid UserId) : DomainEvent;
