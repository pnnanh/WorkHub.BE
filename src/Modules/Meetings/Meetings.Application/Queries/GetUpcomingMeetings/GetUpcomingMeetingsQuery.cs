using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Meetings.Application.Queries.GetUpcomingMeetings;

public sealed record GetUpcomingMeetingsQuery(
    Guid OrganizationId,
    Guid? UserId,
    int DaysAhead = 7
) : IQuery<Result<List<UpcomingMeetingDto>>>;

public sealed record UpcomingMeetingDto(
    Guid Id,
    string Title,
    DateTime StartTime,
    DateTime EndTime,
    int AttendeeCount,
    bool IsOrganizer
);
