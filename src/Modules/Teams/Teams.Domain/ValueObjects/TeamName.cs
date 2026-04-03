using BuildingBlocks.Domain;
using BuildingBlocks.Results;

namespace Teams.Domain.ValueObjects;

public sealed record TeamName : ValueObject
{
    public string Value { get; private init; }

    private TeamName(string value)
    {
        Value = value;
    }

    public static Result<TeamName> Create(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Result<TeamName>.Failure(
                Error.Validation(ErrorCodes.TeamNameEmpty, "Team name is required"));

        if (name.Length < 2)
            return Result<TeamName>.Failure(
                Error.Validation(ErrorCodes.TeamNameTooShort, "Team name must be at least 2 characters"));

        if (name.Length > 100)
            return Result<TeamName>.Failure(
                Error.Validation(ErrorCodes.TeamNameTooLong, "Team name cannot exceed 100 characters"));

        return Result<TeamName>.Success(new TeamName(name.Trim()));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}
