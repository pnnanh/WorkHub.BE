using Microsoft.Extensions.Caching.Distributed;
using SharedKernel.Application;
using System.Text.Json;

namespace Infrastructure.Security;

/// <summary>
/// Service for managing revoked/blacklisted JWT tokens
/// </summary>
public interface ITokenBlacklistService
{
    /// <summary>
    /// Add a token to the blacklist
    /// </summary>
    Task BlacklistTokenAsync(string token, DateTime expiresAt, CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if a token is blacklisted
    /// </summary>
    Task<bool> IsBlacklistedAsync(string token, CancellationToken cancellationToken = default);

    /// <summary>
    /// Blacklist all tokens for a user (e.g., on password change)
    /// </summary>
    Task BlacklistUserTokensAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if all user tokens are blacklisted
    /// </summary>
    Task<bool> AreUserTokensBlacklistedAsync(Guid userId, DateTime tokenIssuedAt, CancellationToken cancellationToken = default);
}

/// <summary>
/// Redis-based token blacklist implementation
/// </summary>
public sealed class TokenBlacklistService : ITokenBlacklistService, ITokenRevocationService
{
    private readonly IDistributedCache _cache;

    public TokenBlacklistService(IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task BlacklistTokenAsync(string token, DateTime expiresAt, CancellationToken cancellationToken = default)
    {
        var tokenHash = HashToken(token);
        var cacheKey = $"blacklist:token:{tokenHash}";
        var ttl = expiresAt - DateTime.UtcNow;

        if (ttl > TimeSpan.Zero)
        {
            await _cache.SetStringAsync(cacheKey, "1", new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = ttl
            }, cancellationToken);
        }
    }

    public async Task<bool> IsBlacklistedAsync(string token, CancellationToken cancellationToken = default)
    {
        var tokenHash = HashToken(token);
        var cacheKey = $"blacklist:token:{tokenHash}";
        var value = await _cache.GetStringAsync(cacheKey, cancellationToken);
        return value != null;
    }

    public async Task BlacklistUserTokensAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"blacklist:user:{userId}";
        var blacklistEntry = new UserTokenBlacklist
        {
            UserId = userId,
            BlacklistedAt = DateTime.UtcNow
        };

        // Store for 24 hours (typical JWT max lifetime)
        await _cache.SetStringAsync(
            cacheKey,
            JsonSerializer.Serialize(blacklistEntry),
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24)
            },
            cancellationToken);
    }

    public async Task<bool> AreUserTokensBlacklistedAsync(Guid userId, DateTime tokenIssuedAt, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"blacklist:user:{userId}";
        var value = await _cache.GetStringAsync(cacheKey, cancellationToken);

        if (value == null)
            return false;

        var blacklist = JsonSerializer.Deserialize<UserTokenBlacklist>(value);
        
        // If token was issued before the blacklist, it's blacklisted
        return blacklist != null && tokenIssuedAt < blacklist.BlacklistedAt;
    }

    public Task RevokeAsync(string token, CancellationToken cancellationToken = default)
    {
        // Fallback TTL of 24h when exact JWT expiry is not supplied.
        return BlacklistTokenAsync(token, DateTime.UtcNow.AddHours(24), cancellationToken);
    }

    public Task RevokeAllUserSessionsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return BlacklistUserTokensAsync(userId, cancellationToken);
    }

    private static string HashToken(string token)
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var hash = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(token));
        return Convert.ToBase64String(hash);
    }
}

internal sealed class UserTokenBlacklist
{
    public Guid UserId { get; set; }
    public DateTime BlacklistedAt { get; set; }
}
