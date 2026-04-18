using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Calendar.Domain.Repositories;
using Calendar.Domain.ValueObjects;
using SharedKernel.Interfaces;

namespace Calendar.Application.Queries.GetAvailability;

/// <summary>
/// Calculates free/busy availability for a user over a date range.
/// Algorithm: Interval Sweep (O(n log n)):
///   1. Fetch all user events in range from DB.
///   2. Sort by StartTime.
///   3. Merge overlapping busy intervals.
///   4. Invert against working hours to produce free slots.
/// </summary>
internal sealed class GetAvailabilityQueryHandler : IQueryHandler<GetAvailabilityQuery, Result<List<AvailabilitySlotDto>>>
{
    private static readonly TimeSpan WorkDayStart = TimeSpan.FromHours(9);
    private static readonly TimeSpan WorkDayEnd = TimeSpan.FromHours(18);
    private const int MinSlotMinutes = 15;

    private readonly ICalendarEventRepository _repository;
    private readonly ICurrentUserService _currentUserService;

    public GetAvailabilityQueryHandler(
        ICalendarEventRepository repository,
        ICurrentUserService currentUserService)
    {
        _repository = repository;
        _currentUserService = currentUserService;
    }

    public async Task<Result<List<AvailabilitySlotDto>>> Handle(
        GetAvailabilityQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<List<AvailabilitySlotDto>>.Failure(
                Error.Unauthorized(ErrorCodes.AuthUnauthorized, "User must be authenticated"));

        if (request.UserId != currentUserId)
            return Result<List<AvailabilitySlotDto>>.Failure(
                Error.Forbidden(ErrorCodes.AuthForbidden, "You can only view your own availability"));

        if (request.EndDate <= request.StartDate)
            return Result<List<AvailabilitySlotDto>>.Failure(
                Error.Validation(ErrorCodes.DateTimeRangeInvalidRange, "End date must be after start date"));

        var maxRangeDays = 60;
        if ((request.EndDate - request.StartDate).TotalDays > maxRangeDays)
            return Result<List<AvailabilitySlotDto>>.Failure(
                Error.Validation(ErrorCodes.CalendarDateRangeTooLarge,
                    $"Date range cannot exceed {maxRangeDays} days"));

        // 1. Fetch all events for user in the range
        var events = await _repository.GetByUserIdAsync(
            request.UserId,
            request.StartDate.Date,
            request.EndDate.Date.AddDays(1),
            cancellationToken);

        // 2. Build list of busy intervals (sorted by start)
        var busyIntervals = events
            .Select(e => (Start: e.TimeRange.StartTime, End: e.TimeRange.EndTime))
            .OrderBy(i => i.Start)
            .ToList();

        // 3. Merge overlapping busy intervals (interval sweep)
        var mergedBusy = MergeIntervals(busyIntervals);

        // 4. For each day in range, compute free slots within working hours
        var result = new List<AvailabilitySlotDto>();
        var currentDay = request.StartDate.Date;
        var endDay = request.EndDate.Date;

        while (currentDay <= endDay)
        {
            // Skip weekends
            if (currentDay.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                currentDay = currentDay.AddDays(1);
                continue;
            }

            var dayWorkStart = currentDay + WorkDayStart;
            var dayWorkEnd = currentDay + WorkDayEnd;

            // Get busy intervals that overlap with this day's working hours
            var dayBusy = mergedBusy
                .Where(b => b.End > dayWorkStart && b.Start < dayWorkEnd)
                .Select(b => (
                    Start: b.Start < dayWorkStart ? dayWorkStart : b.Start,
                    End: b.End > dayWorkEnd ? dayWorkEnd : b.End))
                .ToList();

            // Invert to get free slots
            var cursor = dayWorkStart;
            foreach (var busy in dayBusy)
            {
                if (busy.Start > cursor && (busy.Start - cursor).TotalMinutes >= MinSlotMinutes)
                    result.Add(new AvailabilitySlotDto(cursor, busy.Start, IsAvailable: true));

                // Mark busy period
                result.Add(new AvailabilitySlotDto(busy.Start, busy.End, IsAvailable: false));
                cursor = busy.End;
            }

            // Remaining free time after last busy block
            if (cursor < dayWorkEnd && (dayWorkEnd - cursor).TotalMinutes >= MinSlotMinutes)
                result.Add(new AvailabilitySlotDto(cursor, dayWorkEnd, IsAvailable: true));

            currentDay = currentDay.AddDays(1);
        }

        return Result<List<AvailabilitySlotDto>>.Success(result);
    }

    /// <summary>
    /// Merges overlapping/adjacent intervals. Input must be sorted by Start.
    /// O(n) after sort.
    /// </summary>
    private static List<(DateTime Start, DateTime End)> MergeIntervals(
        List<(DateTime Start, DateTime End)> intervals)
    {
        var merged = new List<(DateTime Start, DateTime End)>();
        if (intervals.Count == 0) return merged;

        var (currentStart, currentEnd) = intervals[0];

        for (var i = 1; i < intervals.Count; i++)
        {
            var (start, end) = intervals[i];

            if (start <= currentEnd)
            {
                // Overlapping or adjacent — extend current
                currentEnd = currentEnd > end ? currentEnd : end;
            }
            else
            {
                merged.Add((currentStart, currentEnd));
                currentStart = start;
                currentEnd = end;
            }
        }

        merged.Add((currentStart, currentEnd));
        return merged;
    }
}
