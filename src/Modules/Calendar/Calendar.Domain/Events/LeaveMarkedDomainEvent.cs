using BuildingBlocks.Domain;
using SharedKernel.Domain.Enums;

namespace Calendar.Domain.Events;

public sealed record LeaveMarkedDomainEvent(
    Guid CalendarEventId,
    Guid UserId,
    DateTime StartDate,
    DateTime EndDate,
    LeaveType LeaveType) : DomainEvent;
