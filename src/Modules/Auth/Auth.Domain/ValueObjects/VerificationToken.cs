using BuildingBlocks.Domain;
using BuildingBlocks.Results;

namespace Auth.Domain.ValueObjects;

public sealed record VerificationToken : ValueObject
{
    public string Value { get; private init; }
    public DateTime ExpiresAt { get; private init; }

    private VerificationToken(string value, DateTime expiresAt)
    {
        Value = value;
        ExpiresAt = expiresAt;
    }

    public static Result<VerificationToken> Create(DateTime utcNow, int validityHours = 24)
    {
        var token = GenerateSecureToken();
        var expiresAt = utcNow.AddHours(validityHours);
        
        return Result<VerificationToken>.Success(new VerificationToken(token, expiresAt));
    }

    public bool IsExpired(DateTime utcNow) => utcNow > ExpiresAt;

    public bool IsValid(string token, DateTime utcNow) => 
        !IsExpired(utcNow) && Value.Equals(token, StringComparison.Ordinal);

    private static string GenerateSecureToken()
    {
        var bytes = new byte[32];
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        rng.GetBytes(bytes);
        return Convert.ToBase64String(bytes).Replace("+", "-").Replace("/", "_").TrimEnd('=');
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
        yield return ExpiresAt;
    }
}
