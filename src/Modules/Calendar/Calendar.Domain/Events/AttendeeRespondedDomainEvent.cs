using BuildingBlocks.Domain;
using SharedKernel.Domain.Enums;

namespace Calendar.Domain.Events;

public sealed record AttendeeRespondedDomainEvent(
    Guid CalendarEventId,
    Guid UserId,
    AttendeeResponseStatus ResponseStatus) : DomainEvent;
