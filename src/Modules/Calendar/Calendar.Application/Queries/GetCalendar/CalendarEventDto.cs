using SharedKernel.Domain.Enums;

namespace Calendar.Application.Queries.GetCalendar;

public sealed record CalendarEventDto(
    Guid Id,
    string Title,
    string? Description,
    DateTime StartTime,
    DateTime EndTime,
    EventType EventType,
    string? Location,
    bool IsAllDay,
    Guid CreatorId,
    int AttendeeCount);
