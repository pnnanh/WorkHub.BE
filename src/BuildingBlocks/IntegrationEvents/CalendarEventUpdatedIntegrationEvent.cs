using BuildingBlocks.Domain;

namespace BuildingBlocks.IntegrationEvents;

public sealed record CalendarEventUpdatedIntegrationEvent(
    Guid CalendarEventId,
    string Title,
    DateTime StartTime,
    DateTime EndTime,
    List<Guid> AttendeeIds) : DomainEvent;
