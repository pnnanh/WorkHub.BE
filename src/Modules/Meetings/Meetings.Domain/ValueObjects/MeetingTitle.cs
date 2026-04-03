using BuildingBlocks.Domain;
using BuildingBlocks.Results;

namespace Meetings.Domain.ValueObjects;

public sealed record MeetingTitle : ValueObject
{
    public string Value { get; private init; }

    private MeetingTitle(string value)
    {
        Value = value;
    }

    public static Result<MeetingTitle> Create(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            return Result<MeetingTitle>.Failure(
                Error.Validation(ErrorCodes.MeetingTitleEmpty, "Meeting title is required"));

        if (title.Length < 3)
            return Result<MeetingTitle>.Failure(
                Error.Validation(ErrorCodes.MeetingTitleTooShort, "Meeting title must be at least 3 characters"));

        if (title.Length > 200)
            return Result<MeetingTitle>.Failure(
                Error.Validation(ErrorCodes.MeetingTitleTooLong, "Meeting title cannot exceed 200 characters"));

        return Result<MeetingTitle>.Success(new MeetingTitle(title.Trim()));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}
