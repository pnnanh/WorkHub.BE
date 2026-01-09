namespace Calendar.Application.Queries.SuggestMeetingTimes;

public sealed record TimeSlotDto(
    DateTime StartTime,
    DateTime EndTime);
