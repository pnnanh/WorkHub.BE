using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using MediatR;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles MeetingCreatedDomainEvent and notifies all attendees
/// </summary>
public class MeetingCreatedNotificationHandler : INotificationHandler<MeetingCreatedIntegrationEvent>
{
    private readonly INotificationRepository _repository;
    private readonly IIdempotencyStore _idempotency;
    private readonly ILogger<MeetingCreatedNotificationHandler> _logger;

    public MeetingCreatedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<MeetingCreatedNotificationHandler> _logger)
    {
        _repository = repository;
        _idempotency = idempotency;
        this._logger = _logger;
    }

    public async Task Handle(MeetingCreatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var messageId = notification.EventId;
        var handlerType = nameof(MeetingCreatedNotificationHandler);

        try
        {
            if (await _idempotency.HasProcessedAsync(messageId, handlerType, cancellationToken))
            {
                _logger.LogInformation("Duplicate MeetingCreated event {MessageId}, skipping", messageId);
                return;
            }

            // Notify all attendees about the meeting
            foreach (var attendeeId in notification.AttendeeIds)
            {
                var notificationResult = Notification.Create(
                    userId: attendeeId,
                    type: NotificationType.Info,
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
                }
            }

            await _idempotency.MarkAsProcessedAsync(
                messageId,
                handlerType,
                $"Notified {notification.AttendeeIds.Count} attendees",
                cancellationToken);

            _logger.LogInformation(
                "Created meeting invitation notifications for {Count} attendees, MeetingId {MeetingId}",
                notification.AttendeeIds.Count, notification.MeetingId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to create notifications for MeetingCreated event {MeetingId}, MessageId {MessageId}",
                notification.MeetingId, messageId);

            await _idempotency.MarkAsFailedAsync(messageId, handlerType, ex.Message, cancellationToken);
        }
    }
}
