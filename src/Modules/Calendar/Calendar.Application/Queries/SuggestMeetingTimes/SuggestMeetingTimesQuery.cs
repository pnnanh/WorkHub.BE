using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Calendar.Application.Queries.SuggestMeetingTimes;

public sealed record SuggestMeetingTimesQuery(
    List<Guid> AttendeeIds,
    int DurationMinutes,
    DateTime StartDate,
    DateTime EndDate) : IQuery<Result<List<TimeSlotDto>>>;
