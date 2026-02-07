using HotChocolate;
using HotChocolate.Execution;
using HotChocolate.Subscriptions;
using HotChocolate.Types;

namespace WebApi.GraphQL.Subscriptions;

/// <summary>
/// GraphQL subscriptions for real-time updates
/// </summary>
public class Subscription
{
    /// <summary>
    /// Subscribe to task updates
    /// </summary>
    [Subscribe]
    [Topic("task-updated-{taskId}")]
    public TaskUpdatedEvent OnTaskUpdated(
        [ID] Guid taskId,
        [EventMessage] TaskUpdatedEvent taskEvent)
    {
        return taskEvent;
    }

    /// <summary>
    /// Subscribe to new tasks in organization
    /// </summary>
    [Subscribe]
    [Topic("task-created-{organizationId}")]
    public TaskCreatedEvent OnTaskCreated(
        [ID] Guid organizationId,
        [EventMessage] TaskCreatedEvent taskEvent)
    {
        return taskEvent;
    }

    /// <summary>
    /// Subscribe to task status changes
    /// </summary>
    [Subscribe]
    [Topic("task-status-changed-{taskId}")]
    public TaskStatusChangedEvent OnTaskStatusChanged(
        [ID] Guid taskId,
        [EventMessage] TaskStatusChangedEvent taskEvent)
    {
        return taskEvent;
    }

    /// <summary>
    /// Subscribe to new notifications for user
    /// </summary>
    [Subscribe]
    [Topic("notification-{userId}")]
    public NotificationReceivedEvent OnNotificationReceived(
        [ID] Guid userId,
        [EventMessage] NotificationReceivedEvent notification)
    {
        return notification;
    }

    /// <summary>
    /// Subscribe to new chat messages in room
    /// </summary>
    [Subscribe]
    [Topic("chat-message-{roomId}")]
    public ChatMessageEvent OnChatMessage(
        [ID] Guid roomId,
        [EventMessage] ChatMessageEvent message)
    {
        return message;
    }

    /// <summary>
    /// Subscribe to user presence changes
    /// </summary>
    [Subscribe]
    [Topic("user-presence")]
    public UserPresenceEvent OnUserPresenceChanged(
        [EventMessage] UserPresenceEvent presenceEvent)
    {
        return presenceEvent;
    }

    // ============================================
    // MEETINGS SUBSCRIPTIONS
    // ============================================

    /// <summary>
    /// Subscribe to meeting reminders for user
    /// </summary>
    [Subscribe]
    [Topic("meeting-reminder-{userId}")]
    public MeetingReminderEvent OnMeetingReminder(
        [ID] Guid userId,
        [EventMessage] MeetingReminderEvent reminderEvent)
    {
        return reminderEvent;
    }

    /// <summary>
    /// Subscribe to meeting status changes
    /// </summary>
    [Subscribe]
    [Topic("meeting-status-{meetingId}")]
    public MeetingStatusChangedEvent OnMeetingStatusChanged(
        [ID] Guid meetingId,
        [EventMessage] MeetingStatusChangedEvent statusEvent)
    {
        return statusEvent;
    }

    /// <summary>
    /// Subscribe to meeting created in organization
    /// </summary>
    [Subscribe]
    [Topic("meeting-created-{organizationId}")]
    public MeetingCreatedEvent OnMeetingCreated(
        [ID] Guid organizationId,
        [EventMessage] MeetingCreatedEvent meetingEvent)
    {
        return meetingEvent;
    }
}

// Event DTOs
public record TaskUpdatedEvent(
    Guid TaskId,
    string Title,
    string Status,
    string Priority,
    DateTime UpdatedAt,
    Guid UpdatedBy);

public record TaskCreatedEvent(
    Guid TaskId,
    Guid OrganizationId,
    string Title,
    string Status,
    DateTime CreatedAt,
    Guid CreatedBy);

public record TaskStatusChangedEvent(
    Guid TaskId,
    string OldStatus,
    string NewStatus,
    DateTime ChangedAt,
    Guid ChangedBy);

public record NotificationReceivedEvent(
    Guid NotificationId,
    Guid UserId,
    string Type,
    string Message,
    DateTime CreatedAt);

public record ChatMessageEvent(
    Guid MessageId,
    Guid RoomId,
    Guid SenderId,
    string SenderName,
    string Content,
    DateTime SentAt);

public record UserPresenceEvent(
    Guid UserId,
    string Username,
    bool IsOnline,
    DateTime Timestamp);

// ============================================
// MEETINGS EVENT DTOS
// ============================================

public record MeetingReminderEvent(
    Guid MeetingId,
    Guid UserId,
    string Title,
    DateTime StartTime,
    int MinutesUntilStart);

public record MeetingStatusChangedEvent(
    Guid MeetingId,
    string OldStatus,
    string NewStatus,
    DateTime ChangedAt);

public record MeetingCreatedEvent(
    Guid MeetingId,
    Guid OrganizationId,
    string Title,
    DateTime StartTime,
    DateTime CreatedAt,
    Guid CreatedBy);

