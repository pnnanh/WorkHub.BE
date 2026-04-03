using BuildingBlocks.Domain;
using BuildingBlocks.Results;
using System.Text.RegularExpressions;

namespace SharedKernel.Domain.ValueObjects;

/// <summary>
/// Phone number value object with validation
/// </summary>
public sealed record PhoneNumber : ValueObject
{
    private static readonly Regex PhoneRegex = new(
        @"^\+?[1-9]\d{1,14}$",
        RegexOptions.Compiled);

    public string Value { get; init; }

    private PhoneNumber(string value)
    {
        Value = value;
    }

    public static Result<PhoneNumber> Create(string phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            return Result<PhoneNumber>.Failure(
                Error.Validation(ErrorCodes.PhoneNumberEmpty, "Phone number cannot be empty"));
        }

        var cleanedNumber = phoneNumber.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "");

        if (cleanedNumber.Length < 10 || cleanedNumber.Length > 15)
        {
            return Result<PhoneNumber>.Failure(
                Error.Validation(ErrorCodes.PhoneNumberInvalidLength, "Phone number must be between 10 and 15 digits"));
        }

        if (!PhoneRegex.IsMatch(cleanedNumber))
        {
            return Result<PhoneNumber>.Failure(
                Error.Validation(ErrorCodes.PhoneNumberInvalidFormat, "Phone number format is invalid"));
        }

        return Result<PhoneNumber>.Success(new PhoneNumber(cleanedNumber));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;

    public static implicit operator string(PhoneNumber phoneNumber) => phoneNumber.Value;
}
