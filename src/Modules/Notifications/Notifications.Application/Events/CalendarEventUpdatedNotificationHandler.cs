using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using MediatR;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles CalendarEventUpdatedDomainEvent and notifies attendees about changes
/// </summary>
public class CalendarEventUpdatedNotificationHandler : INotificationHandler<CalendarEventUpdatedIntegrationEvent>
{
    private readonly INotificationRepository _repository;
    private readonly IIdempotencyStore _idempotency;
    private readonly ILogger<CalendarEventUpdatedNotificationHandler> _logger;

    public CalendarEventUpdatedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<CalendarEventUpdatedNotificationHandler> logger)
    {
        _repository = repository;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Handle(CalendarEventUpdatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var messageId = notification.EventId;
        var handlerType = nameof(CalendarEventUpdatedNotificationHandler);

        try
        {
            if (await _idempotency.HasProcessedAsync(messageId, handlerType, cancellationToken))
            {
                _logger.LogInformation("Duplicate CalendarEventUpdated event {MessageId}, skipping", messageId);
                return;
            }

            // Note: In production, you'd query the calendar event to get attendees
            // For now, this demonstrates the pattern
            // You would notify all attendees that the event time/details changed

            await _idempotency.MarkAsProcessedAsync(
                messageId,
                handlerType,
                $"EventId: {notification.EventId}",
                cancellationToken);

            _logger.LogInformation(
                "Processed CalendarEventUpdated for event {EventId}",
                notification.EventId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to process CalendarEventUpdated, MessageId {MessageId}",
                messageId);

            await _idempotency.MarkAsFailedAsync(messageId, handlerType, ex.Message, cancellationToken);
        }
    }
}
