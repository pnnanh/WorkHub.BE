using BuildingBlocks.Domain;

namespace BuildingBlocks.IntegrationEvents;

public sealed record CalendarEventCreatedIntegrationEvent(
    Guid CalendarEventId,
    Guid CreatorId,
    string Title,
    DateTime StartTime,
    DateTime EndTime,
    string EventType,
    List<Guid> AttendeeIds) : DomainEvent;
