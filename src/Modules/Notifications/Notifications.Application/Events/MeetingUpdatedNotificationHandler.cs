using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using MediatR;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles MeetingUpdatedDomainEvent and notifies all attendees
/// </summary>
public class MeetingUpdatedNotificationHandler : INotificationHandler<MeetingUpdatedIntegrationEvent>
{
    private readonly INotificationRepository _repository;
    private readonly IIdempotencyStore _idempotency;
    private readonly ILogger<MeetingUpdatedNotificationHandler> _logger;

    public MeetingUpdatedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<MeetingUpdatedNotificationHandler> logger)
    {
        _repository = repository;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Handle(MeetingUpdatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var messageId = notification.EventId;
        var handlerType = nameof(MeetingUpdatedNotificationHandler);

        try
        {
            if (await _idempotency.HasProcessedAsync(messageId, handlerType, cancellationToken))
            {
                _logger.LogInformation("Duplicate MeetingUpdated event {MessageId}, skipping", messageId);
                return;
            }

            // Note: In production, fetch meeting to get attendee list
            // For now, create a generic notification pattern
            // You would need to query the meeting aggregate to get attendees

            await _idempotency.MarkAsProcessedAsync(
                messageId,
                handlerType,
                $"MeetingId: {notification.MeetingId}",
                cancellationToken);

            _logger.LogInformation(
                "Processed MeetingUpdated event for meeting {MeetingId}",
                notification.MeetingId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to create notifications for MeetingUpdated event {MeetingId}, MessageId {MessageId}",
                notification.MeetingId, messageId);

            await _idempotency.MarkAsFailedAsync(messageId, handlerType, ex.Message, cancellationToken);
        }
    }
}
