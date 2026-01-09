using BuildingBlocks.Domain;

namespace Calendar.Domain.Events;

public sealed record AttendeeAddedDomainEvent(
    Guid CalendarEventId,
    Guid UserId) : DomainEvent;
