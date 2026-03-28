using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;

namespace Notifications.Application.Events;

/// <summary>
/// Handles MeetingUpdatedDomainEvent and notifies all attendees
/// </summary>
public class MeetingUpdatedNotificationHandler : IdempotentDomainEventHandler<MeetingUpdatedIntegrationEvent>
{
    public MeetingUpdatedNotificationHandler(
        IIdempotencyStore idempotency,
        ILogger<MeetingUpdatedNotificationHandler> logger)
        : base(idempotency, logger)
    {
    }

    protected override Task<string> HandleCoreAsync(MeetingUpdatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        Logger.LogInformation("Processed MeetingUpdated event for meeting {MeetingId}", notification.MeetingId);
        return Task.FromResult($"MeetingId: {notification.MeetingId}");
    }
}
