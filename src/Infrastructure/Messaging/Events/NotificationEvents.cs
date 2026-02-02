using BuildingBlocks.Messaging;
using SharedKernel.Domain.Enums;

namespace Infrastructure.Messaging.Events;

/// <summary>
/// Integration event for sending notifications via message queue
/// </summary>
public sealed record SendNotificationEvent : IntegrationEvent
{
    /// <summary>
    /// User ID to receive the notification
    /// </summary>
    public Guid UserId { get; init; }

    /// <summary>
    /// Title of the notification
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// Message content
    /// </summary>
    public required string Message { get; init; }

    /// <summary>
    /// Type of notification
    /// </summary>
    public NotificationType Type { get; init; }

    /// <summary>
    /// Related entity ID (e.g., TaskId, MeetingId)
    /// </summary>
    public Guid? RelatedEntityId { get; init; }

    /// <summary>
    /// Related entity type name
    /// </summary>
    public string? RelatedEntityType { get; init; }

    /// <summary>
    /// Action URL for the notification
    /// </summary>
    public string? ActionUrl { get; init; }

    /// <summary>
    /// Additional metadata
    /// </summary>
    public Dictionary<string, string>? Metadata { get; init; }
}

/// <summary>
/// Integration event for sending batch notifications
/// </summary>
public sealed record SendBatchNotificationEvent : IntegrationEvent
{
    /// <summary>
    /// List of user IDs to receive the notification
    /// </summary>
    public required List<Guid> UserIds { get; init; }

    /// <summary>
    /// Title of the notification
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// Message content
    /// </summary>
    public required string Message { get; init; }

    /// <summary>
    /// Type of notification
    /// </summary>
    public NotificationType Type { get; init; }

    /// <summary>
    /// Related entity ID
    /// </summary>
    public Guid? RelatedEntityId { get; init; }

    /// <summary>
    /// Related entity type name
    /// </summary>
    public string? RelatedEntityType { get; init; }
}

/// <summary>
/// Integration event for marking notifications as read
/// </summary>
public sealed record MarkNotificationsReadEvent : IntegrationEvent
{
    /// <summary>
    /// User ID
    /// </summary>
    public Guid UserId { get; init; }

    /// <summary>
    /// List of notification IDs to mark as read (empty = mark all)
    /// </summary>
    public List<Guid> NotificationIds { get; init; } = new();
}
