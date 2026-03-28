using BuildingBlocks.Domain;
using BuildingBlocks.Results;
using System.Text.RegularExpressions;

namespace SharedKernel.Domain.ValueObjects;

/// <summary>
/// Email value object with validation
/// </summary>
public sealed record Email : ValueObject
{
    private static readonly Regex EmailRegex = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public string Value { get; init; }

    private Email(string value)
    {
        Value = value;
    }

    public static Result<Email> Create(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return Result<Email>.Failure(
                Error.Validation("Email.Empty", "Email cannot be empty"));
        }

        if (email.Length > 255)
        {
            return Result<Email>.Failure(
                Error.Validation("Email.TooLong", "Email cannot exceed 255 characters"));
        }

        if (!EmailRegex.IsMatch(email))
        {
            return Result<Email>.Failure(
                Error.Validation("Email.InvalidFormat", "Email format is invalid"));
        }

        return Result<Email>.Success(new Email(email.ToLowerInvariant()));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;

    public static implicit operator string(Email email) => email.Value;
}
