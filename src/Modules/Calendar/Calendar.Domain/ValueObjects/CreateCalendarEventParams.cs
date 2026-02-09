using SharedKernel.Domain.Enums;

namespace Calendar.Domain.ValueObjects;

/// <summary>
/// Value object containing parameters for creating a CalendarEvent aggregate
/// </summary>
public sealed record CreateCalendarEventParams(
    Guid CreatorId,
    string Title,
    DateTime StartTime,
    DateTime EndTime,
    EventType EventType,
    string? Description = null,
    string? Location = null,
    bool IsAllDay = false,
    List<Guid>? AttendeeIds = null
);
