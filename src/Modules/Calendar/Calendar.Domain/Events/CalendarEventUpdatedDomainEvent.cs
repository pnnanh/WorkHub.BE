using BuildingBlocks.Domain;

namespace Calendar.Domain.Events;

public sealed record CalendarEventUpdatedDomainEvent(
    Guid CalendarEventId,
    string Title,
    DateTime StartTime,
    DateTime EndTime,
    List<Guid> AttendeeIds) : DomainEvent;
