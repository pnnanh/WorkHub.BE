using BuildingBlocks.Domain;
using BuildingBlocks.Results;
using Auth.Domain.Events;

namespace Auth.Domain.Aggregates;

public record RefreshTokenId(Guid Value);

public class RefreshToken : AggregateRoot<RefreshTokenId>
{
    public Guid UserId { get; private set; }
    public string Token { get; private set; } = string.Empty;
    public DateTime ExpiresAt { get; private set; }
    public new DateTime CreatedAt { get; private set; }
    public bool IsRevoked { get; private set; }
    public DateTime? RevokedAt { get; private set; }

    private RefreshToken() { }

    private RefreshToken(
        RefreshTokenId id,
        Guid userId,
        string token,
        DateTime expiresAt,
        DateTime utcNow)
    {
        Id = id;
        UserId = userId;
        Token = token;
        ExpiresAt = expiresAt;
        CreatedAt = utcNow;
        IsRevoked = false;
    }

    public static Result<RefreshToken> Create(Guid userId, DateTime utcNow, int validityDays = 7)
    {
        if (userId == Guid.Empty)
            return Result<RefreshToken>.Failure(
                Error.Validation(ErrorCodes.RefreshTokenInvalidUser, "User ID is required"));

        var token = GenerateSecureToken();
        var expiresAt = utcNow.AddDays(validityDays);

        var refreshToken = new RefreshToken(
            new RefreshTokenId(Guid.NewGuid()),
            userId,
            token,
            expiresAt,
            utcNow);

        return Result<RefreshToken>.Success(refreshToken);
    }

    public Result Revoke(DateTime utcNow)
    {
        if (IsRevoked)
            return Result.Failure(
                Error.Validation(ErrorCodes.RefreshTokenAlreadyRevoked, "Token is already revoked"));

        IsRevoked = true;
        RevokedAt = utcNow;

        RaiseDomainEvent(new UserLoggedOutDomainEvent(UserId, Id.Value, RevokedAt.Value));

        return Result.Success();
    }

    public bool IsExpired(DateTime utcNow) => utcNow > ExpiresAt;

    public bool IsValid(DateTime utcNow) => !IsRevoked && !IsExpired(utcNow);

    private static string GenerateSecureToken()
    {
        var bytes = new byte[64];
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        rng.GetBytes(bytes);
        return Convert.ToBase64String(bytes);
    }
}
