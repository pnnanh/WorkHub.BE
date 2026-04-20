namespace Calendar.Domain.ValueObjects;

/// <summary>
/// Defines how an event repeats. Modelled after RFC 5545 RRULE.
/// </summary>
public sealed record RecurrenceRule
{
    /// <summary>How the event repeats.</summary>
    public RecurrenceFrequency Frequency { get; init; }

    /// <summary>Interval between occurrences (e.g. every 2 weeks → Interval=2, Frequency=Weekly).</summary>
    public int Interval { get; init; } = 1;

    /// <summary>
    /// Days of the week on which the event occurs (used for Weekly recurrence).
    /// Each value is 0=Sunday … 6=Saturday.
    /// </summary>
    public IReadOnlyList<int> DaysOfWeek { get; init; } = Array.Empty<int>();

    /// <summary>Hard end date for the recurrence series (UTC). Mutually exclusive with <see cref="Count"/>.</summary>
    public DateTime? EndDate { get; init; }

    /// <summary>Maximum number of occurrences. Mutually exclusive with <see cref="EndDate"/>.</summary>
    public int? Count { get; init; }

    private RecurrenceRule() { }

    public static RecurrenceRule Create(
        RecurrenceFrequency frequency,
        int interval = 1,
        IReadOnlyList<int>? daysOfWeek = null,
        DateTime? endDate = null,
        int? count = null)
    {
        if (interval < 1)
            throw new ArgumentOutOfRangeException(nameof(interval), "Interval must be at least 1.");

        if (endDate.HasValue && count.HasValue)
            throw new InvalidOperationException("Specify either EndDate or Count, not both.");

        return new RecurrenceRule
        {
            Frequency  = frequency,
            Interval   = interval,
            DaysOfWeek = daysOfWeek ?? Array.Empty<int>(),
            EndDate    = endDate,
            Count      = count
        };
    }
}

public enum RecurrenceFrequency
{
    Daily   = 1,
    Weekly  = 2,
    Monthly = 3,
    Yearly  = 4
}
