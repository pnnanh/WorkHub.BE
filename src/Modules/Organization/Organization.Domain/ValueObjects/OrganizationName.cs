using BuildingBlocks.Domain;
using BuildingBlocks.Results;

namespace Organization.Domain.ValueObjects;

public sealed record OrganizationName : ValueObject
{
    public string Value { get; private init; }

    private OrganizationName(string value)
    {
        Value = value;
    }

    public static Result<OrganizationName> Create(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Result<OrganizationName>.Failure(
                Error.Validation(ErrorCodes.OrganizationNameEmpty, "Organization name is required"));

        if (name.Length < 2)
            return Result<OrganizationName>.Failure(
                Error.Validation(ErrorCodes.OrganizationNameTooShort, "Organization name must be at least 2 characters"));

        if (name.Length > 100)
            return Result<OrganizationName>.Failure(
                Error.Validation(ErrorCodes.OrganizationNameTooLong, "Organization name cannot exceed 100 characters"));

        return Result<OrganizationName>.Success(new OrganizationName(name.Trim()));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}
