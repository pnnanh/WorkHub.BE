using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using MediatR;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles CalendarEventCreatedDomainEvent and notifies invited attendees
/// </summary>
public class CalendarEventCreatedNotificationHandler : INotificationHandler<CalendarEventCreatedIntegrationEvent>
{
    private readonly INotificationRepository _repository;
    private readonly IIdempotencyStore _idempotency;
    private readonly ILogger<CalendarEventCreatedNotificationHandler> _logger;

    public CalendarEventCreatedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<CalendarEventCreatedNotificationHandler> logger)
    {
        _repository = repository;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Handle(CalendarEventCreatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var messageId = notification.EventId;
        var handlerType = nameof(CalendarEventCreatedNotificationHandler);

        try
        {
            if (await _idempotency.HasProcessedAsync(messageId, handlerType, cancellationToken))
            {
                _logger.LogInformation("Duplicate CalendarEventCreated event {MessageId}, skipping", messageId);
                return;
            }

            // Notify the event creator
            var notificationResult = Notification.Create(
                userId: notification.CreatorId,
                type: NotificationType.Success,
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
            }

            await _idempotency.MarkAsProcessedAsync(
                messageId,
                handlerType,
                $"EventId: {notification.EventId}",
                cancellationToken);

            _logger.LogInformation(
                "Created notification for calendar event {EventId}",
                notification.EventId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to create notification for CalendarEventCreated, MessageId {MessageId}",
                messageId);

            await _idempotency.MarkAsFailedAsync(messageId, handlerType, ex.Message, cancellationToken);
        }
    }
}
