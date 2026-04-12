using SharedKernel.Domain.Enums;

namespace Meetings.Application.Queries.GetMeetingDetails;

public sealed record MeetingAttendeeDto(
    Guid UserId,
    bool IsRequired,
    AttendeeResponseStatus ResponseStatus,
    DateTime? JoinedAt,
    DateTime? LeftAt);

public sealed record AgendaItemDto(
    Guid Id,
    string Title,
    string? Description,
    int DurationMinutes,
    int Order);

public sealed record ActionItemDto(
    Guid Id,
    string Description,
    Guid? AssignedToId,
    DateTime? DueDate,
    ActionItemStatus Status,
    DateTime? CompletedAt);

public sealed record MeetingDetailsDto(
    Guid Id,
    Guid OrganizerId,
    Guid? OrganizationId,
    Guid? TeamId,
    string Title,
    string? Description,
    DateTime StartTime,
    DateTime EndTime,
    DateTime? ActualStartTime,
    DateTime? ActualEndTime,
    MeetingStatus Status,
    string? Location,
    string? MeetingUrl,
    string? Minutes,
    List<MeetingAttendeeDto> Attendees,
    List<AgendaItemDto> AgendaItems,
    List<ActionItemDto> ActionItems,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
