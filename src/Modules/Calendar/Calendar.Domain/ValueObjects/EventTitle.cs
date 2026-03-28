using BuildingBlocks.Domain;
using BuildingBlocks.Results;

namespace Calendar.Domain.ValueObjects;

public sealed record EventTitle : ValueObject
{
    public string Value { get; private init; }

    private EventTitle(string value)
    {
        Value = value;
    }

    public static Result<EventTitle> Create(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            return Result<EventTitle>.Failure(
                Error.Validation("CalendarEvent.Title.Empty", "Event title is required"));

        if (title.Length < 3)
            return Result<EventTitle>.Failure(
                Error.Validation("CalendarEvent.Title.TooShort", "Event title must be at least 3 characters"));

        if (title.Length > 200)
            return Result<EventTitle>.Failure(
                Error.Validation("CalendarEvent.Title.TooLong", "Event title cannot exceed 200 characters"));

        return Result<EventTitle>.Success(new EventTitle(title.Trim()));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}
