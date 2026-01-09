using BuildingBlocks.Domain;

namespace Calendar.Domain.Events;

public sealed record CalendarEventDeletedDomainEvent(
    Guid CalendarEventId,
    Guid DeletedById,
    List<Guid> AttendeeIds) : DomainEvent;
