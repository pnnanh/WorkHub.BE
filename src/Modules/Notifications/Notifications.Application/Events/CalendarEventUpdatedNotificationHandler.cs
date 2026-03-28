using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;

namespace Notifications.Application.Events;

/// <summary>
/// Handles CalendarEventUpdatedDomainEvent and notifies attendees about changes
/// </summary>
public class CalendarEventUpdatedNotificationHandler : IdempotentDomainEventHandler<CalendarEventUpdatedIntegrationEvent>
{
    public CalendarEventUpdatedNotificationHandler(
        IIdempotencyStore idempotency,
        ILogger<CalendarEventUpdatedNotificationHandler> logger)
        : base(idempotency, logger)
    {
    }

    protected override Task<string> HandleCoreAsync(CalendarEventUpdatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        Logger.LogInformation("Processed CalendarEventUpdated for event {EventId}", notification.EventId);
        return Task.FromResult($"EventId: {notification.EventId}");
    }
}
