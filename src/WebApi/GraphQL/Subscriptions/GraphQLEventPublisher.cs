using HotChocolate.Subscriptions;
using MediatR;
using BuildingBlocks.Application.Events;

namespace WebApi.GraphQL.Subscriptions;

/// <summary>
/// Service to publish GraphQL subscription events
/// </summary>
public interface IGraphQLEventPublisher
{
    // Tasks
    Task PublishTaskUpdatedAsync(TaskUpdatedEvent taskEvent, CancellationToken ct = default);
    Task PublishTaskCreatedAsync(TaskCreatedEvent taskEvent, CancellationToken ct = default);
    Task PublishTaskStatusChangedAsync(TaskStatusChangedEvent taskEvent, CancellationToken ct = default);
    
    // Notifications
    Task PublishNotificationAsync(NotificationReceivedEvent notification, CancellationToken ct = default);
    
    // Chat
    Task PublishChatMessageAsync(ChatMessageEvent message, CancellationToken ct = default);
    
    // Users
    Task PublishUserPresenceAsync(UserPresenceEvent presenceEvent, CancellationToken ct = default);
    
    // Meetings
    Task PublishMeetingReminderAsync(MeetingReminderEvent reminderEvent, CancellationToken ct = default);
    Task PublishMeetingStatusChangedAsync(MeetingStatusChangedEvent statusEvent, CancellationToken ct = default);
    Task PublishMeetingCreatedAsync(MeetingCreatedEvent meetingEvent, CancellationToken ct = default);
}

/// <summary>
/// GraphQL event publisher implementation
/// Also implements IRealtimeEventPublisher for Application Layer
/// </summary>
public class GraphQLEventPublisher : IGraphQLEventPublisher, IRealtimeEventPublisher
{
    private readonly ITopicEventSender _eventSender;

    public GraphQLEventPublisher(ITopicEventSender eventSender)
    {
        _eventSender = eventSender;
    }

    // ============================================
    // IRealtimeEventPublisher Implementation (for Application Layer)
    // ============================================

    public async Task PublishAsync<TEvent>(string topic, TEvent eventData, CancellationToken ct = default)
        where TEvent : class
    {
        await _eventSender.SendAsync(topic, eventData, ct);
    }

    // ============================================
    // IGraphQLEventPublisher Implementation (Presentation-specific)
    // ============================================

    public async Task PublishTaskUpdatedAsync(TaskUpdatedEvent taskEvent, CancellationToken ct = default)
    {
        await _eventSender.SendAsync($"task-updated-{taskEvent.TaskId}", taskEvent, ct);
    }

    public async Task PublishTaskCreatedAsync(TaskCreatedEvent taskEvent, CancellationToken ct = default)
    {
        await _eventSender.SendAsync($"task-created-{taskEvent.OrganizationId}", taskEvent, ct);
    }

    public async Task PublishTaskStatusChangedAsync(TaskStatusChangedEvent taskEvent, CancellationToken ct = default)
    {
        await _eventSender.SendAsync($"task-status-changed-{taskEvent.TaskId}", taskEvent, ct);
    }

    public async Task PublishNotificationAsync(NotificationReceivedEvent notification, CancellationToken ct = default)
    {
        await _eventSender.SendAsync($"notification-{notification.UserId}", notification, ct);
    }

    public async Task PublishChatMessageAsync(ChatMessageEvent message, CancellationToken ct = default)
    {
        await _eventSender.SendAsync($"chat-message-{message.RoomId}", message, ct);
    }

    public async Task PublishUserPresenceAsync(UserPresenceEvent presenceEvent, CancellationToken ct = default)
    {
        await _eventSender.SendAsync("user-presence", presenceEvent, ct);
    }

    // Meetings
    public async Task PublishMeetingReminderAsync(MeetingReminderEvent reminderEvent, CancellationToken ct = default)
    {
        await _eventSender.SendAsync($"meeting-reminder-{reminderEvent.UserId}", reminderEvent, ct);
    }

    public async Task PublishMeetingStatusChangedAsync(MeetingStatusChangedEvent statusEvent, CancellationToken ct = default)
    {
        await _eventSender.SendAsync($"meeting-status-{statusEvent.MeetingId}", statusEvent, ct);
    }

    public async Task PublishMeetingCreatedAsync(MeetingCreatedEvent meetingEvent, CancellationToken ct = default)
    {
        await _eventSender.SendAsync($"meeting-created-{meetingEvent.OrganizationId}", meetingEvent, ct);
    }
}

// ? REMOVED: Domain event handlers moved to Application Layer
// See: src/Tasks/Tasks.Application/EventHandlers/TaskUpdatedToGraphQLHandler.cs
// This follows Clean Architecture - Presentation layer should not handle domain events


