using BuildingBlocks.Domain;
using BuildingBlocks.Result;

namespace Auth.Domain.ValueObjects;

public sealed record PasswordHash : ValueObject
{
    private const int Iterations = 10000;
    private const int SaltSize = 16;
    private const int KeySize = 32;

    public string Value { get; private init; }

    private PasswordHash(string value)
    {
        Value = value;
    }

    public static Result<PasswordHash> Create(string rawPassword)
    {
        if (string.IsNullOrWhiteSpace(rawPassword))
            return Result<PasswordHash>.Failure(
                Error.Validation("Auth.Password.Empty", "Password is required"));

        if (rawPassword.Length < 8)
            return Result<PasswordHash>.Failure(
                Error.Validation("Auth.Password.Length", "Password must be at least 8 characters"));

        if (!rawPassword.Any(char.IsUpper))
            return Result<PasswordHash>.Failure(
                Error.Validation("Auth.Password.Uppercase", "Password must contain at least one uppercase letter"));

        if (!rawPassword.Any(char.IsLower))
            return Result<PasswordHash>.Failure(
                Error.Validation("Auth.Password.Lowercase", "Password must contain at least one lowercase letter"));

        if (!rawPassword.Any(char.IsDigit))
            return Result<PasswordHash>.Failure(
                Error.Validation("Auth.Password.Digit", "Password must contain at least one digit"));

        var hash = Hash(rawPassword);
        return Result<PasswordHash>.Success(new PasswordHash(hash));
    }

    public bool Verify(string rawPassword)
    {
        var parts = Value.Split('.');
        if (parts.Length != 3) return false;
        if (!int.TryParse(parts[0], out var iterations)) return false;
        
        var salt = Convert.FromBase64String(parts[1]);
        var key = Convert.FromBase64String(parts[2]);
        
        using var pbkdf2 = new System.Security.Cryptography.Rfc2898DeriveBytes(
            rawPassword, salt, iterations, System.Security.Cryptography.HashAlgorithmName.SHA256);
        var computed = pbkdf2.GetBytes(key.Length);
        
        return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(computed, key);
    }

    private static string Hash(string password)
    {
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        var salt = new byte[SaltSize];
        rng.GetBytes(salt);
        
        using var pbkdf2 = new System.Security.Cryptography.Rfc2898DeriveBytes(
            password, salt, Iterations, System.Security.Cryptography.HashAlgorithmName.SHA256);
        var key = pbkdf2.GetBytes(KeySize);
        
        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(key)}";
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}
