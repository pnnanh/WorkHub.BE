using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;

namespace Meetings.Application.Queries.GetMeetingAttendees;

public sealed record GetMeetingAttendeesQuery(Guid MeetingId) : IQuery<Result<List<MeetingAttendeeDto>>>;

public sealed record MeetingAttendeeDto(
    Guid UserId,
    string? UserName,
    string? Email,
    bool IsRequired,
    AttendeeResponseStatus ResponseStatus,
    DateTime AddedAt,
    DateTime? RespondedAt
);
