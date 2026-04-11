using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles CalendarEventCreatedDomainEvent and notifies invited attendees
/// </summary>
public class CalendarEventCreatedNotificationHandler : IdempotentDomainEventHandler<CalendarEventCreatedIntegrationEvent>
{
    private readonly INotificationRepository _repository;

    public CalendarEventCreatedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<CalendarEventCreatedNotificationHandler> logger)
        : base(idempotency, logger)
    {
        _repository = repository;
    }

    protected override async Task<string> HandleCoreAsync(CalendarEventCreatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var notificationResult = Notification.Create(
            userId: notification.CreatorId,
            type: NotificationType.MeetingScheduled,
            title: "Calendar Event Created",
            message: $"Your calendar event '{notification.Title}' has been created for {notification.StartTime:g}",
            utcNow: DateTimeOffset.UtcNow.UtcDateTime,
            data: null,
            relatedEntityType: "CalendarEvent",
            relatedEntityId: notification.EventId,
            expiresAt: notification.StartTime.AddDays(1));

        if (notificationResult.IsSuccess)
        {
            await _repository.AddAsync(notificationResult.Value, cancellationToken);
            Logger.LogInformation("Created notification for calendar event {EventId}", notification.EventId);
            return $"NotificationId: {notificationResult.Value.Id.Value}";
        }

        Logger.LogWarning("Skipped calendar event created notification for event {EventId}", notification.EventId);
        return $"EventId: {notification.EventId}, NotificationSkipped: true";
    }
}
