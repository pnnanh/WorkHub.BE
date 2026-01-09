using SharedKernel.Domain.Enums;

namespace Calendar.Application.Queries.GetEventDetails;

public sealed record EventAttendeeDto(
    Guid UserId,
    AttendeeResponseStatus ResponseStatus,
    DateTime AddedAt,
    DateTime? RespondedAt);

public sealed record CalendarEventDetailsDto(
    Guid Id,
    string Title,
    string? Description,
    DateTime StartTime,
    DateTime EndTime,
    EventType EventType,
    string? Location,
    bool IsAllDay,
    Guid CreatorId,
    List<EventAttendeeDto> Attendees,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
