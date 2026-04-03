using BuildingBlocks.Domain;
using BuildingBlocks.Results;

namespace Tasks.Domain.ValueObjects;

public sealed record TaskTitle : ValueObject
{
    public string Value { get; private init; }

    private TaskTitle(string value)
    {
        Value = value;
    }

    public static Result<TaskTitle> Create(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            return Result<TaskTitle>.Failure(
                Error.Validation(ErrorCodes.TaskTitleEmpty, "Task title is required"));

        if (title.Length < 3)
            return Result<TaskTitle>.Failure(
                Error.Validation(ErrorCodes.TaskTitleTooShort, "Task title must be at least 3 characters"));

        if (title.Length > 200)
            return Result<TaskTitle>.Failure(
                Error.Validation(ErrorCodes.TaskTitleTooLong, "Task title cannot exceed 200 characters"));

        return Result<TaskTitle>.Success(new TaskTitle(title.Trim()));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}
