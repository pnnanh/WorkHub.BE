using BuildingBlocks.Domain;
using SharedKernel.Domain.Enums;

namespace Calendar.Domain.Events;

public sealed record CalendarEventCreatedDomainEvent(
    Guid CalendarEventId,
    Guid CreatorId,
    string Title,
    DateTime StartTime,
    DateTime EndTime,
    EventType EventType,
    List<Guid> AttendeeIds) : DomainEvent;
