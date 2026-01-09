using BuildingBlocks.Domain;

namespace Calendar.Domain.Events;

public sealed record AttendeeRemovedDomainEvent(
    Guid CalendarEventId,
    Guid UserId) : DomainEvent;
