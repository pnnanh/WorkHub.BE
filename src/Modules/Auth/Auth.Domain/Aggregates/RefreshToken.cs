using BuildingBlocks.Domain;
using BuildingBlocks.Result;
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
        DateTime expiresAt)
    {
        Id = id;
        UserId = userId;
        Token = token;
        ExpiresAt = expiresAt;
        CreatedAt = DateTime.UtcNow;
        IsRevoked = false;
    }

    public static Result<RefreshToken> Create(Guid userId, int validityDays = 7)
    {
        if (userId == Guid.Empty)
            return Result<RefreshToken>.Failure(
                Error.Validation("RefreshToken.InvalidUser", "User ID is required"));

        var token = GenerateSecureToken();
        var expiresAt = DateTime.UtcNow.AddDays(validityDays);

        var refreshToken = new RefreshToken(
            new RefreshTokenId(Guid.NewGuid()),
            userId,
            token,
            expiresAt);

        return Result<RefreshToken>.Success(refreshToken);
    }

    public Result Revoke()
    {
        if (IsRevoked)
            return Result.Failure(
                Error.Validation("RefreshToken.AlreadyRevoked", "Token is already revoked"));

        IsRevoked = true;
        RevokedAt = DateTime.UtcNow;

        RaiseDomainEvent(new UserLoggedOutDomainEvent(UserId, Id.Value, RevokedAt.Value));

        return Result.Success();
    }

    public bool IsExpired() => DateTime.UtcNow > ExpiresAt;

    public bool IsValid() => !IsRevoked && !IsExpired();

    private static string GenerateSecureToken()
    {
        var bytes = new byte[64];
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        rng.GetBytes(bytes);
        return Convert.ToBase64String(bytes);
    }
}
