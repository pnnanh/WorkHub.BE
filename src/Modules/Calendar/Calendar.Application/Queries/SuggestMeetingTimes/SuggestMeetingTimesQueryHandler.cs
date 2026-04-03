using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Calendar.Domain.Repositories;
using Calendar.Domain.ValueObjects;
using SharedKernel.Application;

namespace Calendar.Application.Queries.SuggestMeetingTimes;

internal sealed class SuggestMeetingTimesQueryHandler
    : IQueryHandler<SuggestMeetingTimesQuery, Result<List<TimeSlotDto>>>
{
    private readonly ICalendarEventRepository _calendarEventRepository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public SuggestMeetingTimesQueryHandler(
        ICalendarEventRepository calendarEventRepository,
        IDateTimeProvider dateTimeProvider)
    {
        _calendarEventRepository = calendarEventRepository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result<List<TimeSlotDto>>> Handle(
        SuggestMeetingTimesQuery request,
        CancellationToken cancellationToken)
    {
        if (request.AttendeeIds.Count == 0)
        {
            return Result<List<TimeSlotDto>>.Failure(
                Error.Validation(ErrorCodes.SuggestMeetingTimesNoAttendees, "At least one attendee is required"));
        }

        if (request.DurationMinutes < 15 || request.DurationMinutes > 480)
        {
            return Result<List<TimeSlotDto>>.Failure(
                Error.Validation(ErrorCodes.SuggestMeetingTimesInvalidDuration, "Duration must be between 15 minutes and 8 hours"));
        }

        // Get all events for all attendees in the date range
        var allEvents = new List<Calendar.Domain.Aggregates.CalendarEvent>();
        foreach (var attendeeId in request.AttendeeIds)
        {
            var events = await _calendarEventRepository.GetByUserIdAsync(
                attendeeId,
                request.StartDate,
                request.EndDate,
                cancellationToken);
            allEvents.AddRange(events);
        }

        // Find free time slots
        var freeSlots = new List<TimeSlotDto>();
        var currentTime = request.StartDate;
        var workDayStart = 9; // 9 AM
        var workDayEnd = 18; // 6 PM

        while (currentTime < request.EndDate)
        {
            // Only consider work hours (9 AM - 6 PM)
            if (currentTime.Hour < workDayStart)
            {
                currentTime = currentTime.Date.AddHours(workDayStart);
                continue;
            }

            if (currentTime.Hour >= workDayEnd)
            {
                currentTime = currentTime.Date.AddDays(1).AddHours(workDayStart);
                continue;
            }

            // Skip weekends
            if (currentTime.DayOfWeek == DayOfWeek.Saturday || currentTime.DayOfWeek == DayOfWeek.Sunday)
            {
                currentTime = currentTime.AddDays(1).Date.AddHours(workDayStart);
                continue;
            }

            var proposedEnd = currentTime.AddMinutes(request.DurationMinutes);
            var proposedRange = DateTimeRange.Create(currentTime, proposedEnd, _dateTimeProvider.UtcNow);

            if (proposedRange.IsSuccess)
            {
                // Check if this slot conflicts with any existing events
                var hasConflict = allEvents.Any(e => e.HasOverlapWith(proposedRange.Value));

                if (!hasConflict)
                {
                    freeSlots.Add(new TimeSlotDto(currentTime, proposedEnd));
                }
            }

            // Move to next 30-minute slot
            currentTime = currentTime.AddMinutes(30);

            // Limit results to 10 suggestions
            if (freeSlots.Count >= 10)
                break;
        }

        return Result<List<TimeSlotDto>>.Success(freeSlots);
    }
}
