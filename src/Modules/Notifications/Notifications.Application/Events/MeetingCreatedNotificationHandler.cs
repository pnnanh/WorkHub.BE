using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles MeetingCreatedDomainEvent and notifies all attendees
/// </summary>
public class MeetingCreatedNotificationHandler : IdempotentDomainEventHandler<MeetingCreatedIntegrationEvent>
{
    private readonly INotificationRepository _repository;

    public MeetingCreatedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<MeetingCreatedNotificationHandler> logger)
        : base(idempotency, logger)
    {
        _repository = repository;
    }

    protected override async Task<string> HandleCoreAsync(MeetingCreatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var notifiedCount = 0;

        foreach (var attendeeId in notification.AttendeeIds)
        {
            var notificationResult = Notification.Create(
                userId: attendeeId,
                type: NotificationType.MeetingScheduled,
                title: "New Meeting Invitation",
                message: $"You've been invited to meeting: {notification.Title}. Starts at {notification.StartTime:g}",
                utcNow: DateTimeOffset.UtcNow.UtcDateTime,
                data: null,
                relatedEntityType: "Meeting",
                relatedEntityId: notification.MeetingId,
                expiresAt: notification.StartTime.AddDays(1));

            if (notificationResult.IsSuccess)
            {
                await _repository.AddAsync(notificationResult.Value, cancellationToken);
                notifiedCount++;
            }
        }

        Logger.LogInformation(
            "Created meeting invitation notifications for {Count} attendees, MeetingId {MeetingId}",
            notifiedCount,
            notification.MeetingId);

        return $"MeetingId: {notification.MeetingId}, NotifiedAttendees: {notifiedCount}";
    }
}
