using BuildingBlocks.Domain;
using BuildingBlocks.Results;

namespace SharedKernel.Domain.ValueObjects;

/// <summary>
/// Address value object
/// </summary>
public sealed record Address : ValueObject
{
    public string Street { get; init; }
    public string City { get; init; }
    public string State { get; init; }
    public string PostalCode { get; init; }
    public string Country { get; init; }

    private Address(string street, string city, string state, string postalCode, string country)
    {
        Street = street;
        City = city;
        State = state;
        PostalCode = postalCode;
        Country = country;
    }

    public static Result<Address> Create(
        string street,
        string city,
        string state,
        string postalCode,
        string country)
    {
        if (string.IsNullOrWhiteSpace(street))
        {
            return Result<Address>.Failure(
                Error.Validation(ErrorCodes.AddressStreetEmpty, "Street cannot be empty"));
        }

        if (string.IsNullOrWhiteSpace(city))
        {
            return Result<Address>.Failure(
                Error.Validation(ErrorCodes.AddressCityEmpty, "City cannot be empty"));
        }

        if (string.IsNullOrWhiteSpace(state))
        {
            return Result<Address>.Failure(
                Error.Validation(ErrorCodes.AddressStateEmpty, "State cannot be empty"));
        }

        if (string.IsNullOrWhiteSpace(postalCode))
        {
            return Result<Address>.Failure(
                Error.Validation(ErrorCodes.AddressPostalCodeEmpty, "Postal code cannot be empty"));
        }

        if (string.IsNullOrWhiteSpace(country))
        {
            return Result<Address>.Failure(
                Error.Validation(ErrorCodes.AddressCountryEmpty, "Country cannot be empty"));
        }

        return Result<Address>.Success(new Address(street, city, state, postalCode, country));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Street;
        yield return City;
        yield return State;
        yield return PostalCode;
        yield return Country;
    }

    public override string ToString() =>
        $"{Street}, {City}, {State} {PostalCode}, {Country}";
}
