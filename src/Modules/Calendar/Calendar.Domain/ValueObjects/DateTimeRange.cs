using BuildingBlocks.Domain;
using BuildingBlocks.Results;

namespace Calendar.Domain.ValueObjects;

public sealed record DateTimeRange : ValueObject
{
    public DateTime StartTime { get; private init; }
    public DateTime EndTime { get; private init; }

    private DateTimeRange(DateTime startTime, DateTime endTime)
    {
        StartTime = startTime;
        EndTime = endTime;
    }

    public static Result<DateTimeRange> Create(DateTime startTime, DateTime endTime, DateTime utcNow)
    {
        if (endTime <= startTime)
            return Result<DateTimeRange>.Failure(
                Error.Validation(ErrorCodes.DateTimeRangeInvalidRange, "End time must be after start time"));

        if (startTime < utcNow.AddMinutes(-5)) // Allow 5 minutes buffer for past events
            return Result<DateTimeRange>.Failure(
                Error.Validation(ErrorCodes.DateTimeRangePastStartTime, "Start time cannot be in the past"));

        return Result<DateTimeRange>.Success(new DateTimeRange(startTime, endTime));
    }

    /// <summary>
    /// Creates a DateTimeRange for read-only operations (conflict checks, availability queries)
    /// without the future-date guard. Only validates start &lt; end.
    /// </summary>
    public static DateTimeRange CreateForRead(DateTime startTime, DateTime endTime)
    {
        if (endTime <= startTime)
            throw new ArgumentException("End time must be after start time", nameof(endTime));

        return new DateTimeRange(startTime, endTime);
    }

    public TimeSpan Duration => EndTime - StartTime;

    public bool OverlapsWith(DateTimeRange other)
    {
        return StartTime < other.EndTime && EndTime > other.StartTime;
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return StartTime;
        yield return EndTime;
    }
}
