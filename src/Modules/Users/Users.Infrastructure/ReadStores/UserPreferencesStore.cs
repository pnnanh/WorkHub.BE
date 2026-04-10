using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Users.Application.Queries.GetUserPreferences;
using Users.Application.ReadStores;

namespace Users.Infrastructure.ReadStores;

public sealed class UserPreferencesStore : IUserPreferencesStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private const string KeyPrefix = "users:preferences:";

    private readonly IDistributedCache _cache;

    public UserPreferencesStore(IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task<UserPreferencesDto> GetAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var key = GetKey(userId);
        var json = await _cache.GetStringAsync(key, cancellationToken);

        if (string.IsNullOrWhiteSpace(json))
            return Default(userId);

        var dto = JsonSerializer.Deserialize<UserPreferencesDto>(json, JsonOptions);
        return dto ?? Default(userId);
    }

    public async Task SetAsync(UserPreferencesDto preferences, CancellationToken cancellationToken = default)
    {
        var key = GetKey(preferences.UserId);
        var json = JsonSerializer.Serialize(preferences, JsonOptions);

        var options = new DistributedCacheEntryOptions
        {
            SlidingExpiration = TimeSpan.FromDays(30)
        };

        await _cache.SetStringAsync(key, json, options, cancellationToken);
    }

    private static string GetKey(Guid userId) => $"{KeyPrefix}{userId:N}";

    private static UserPreferencesDto Default(Guid userId) => new(
        userId,
        Theme: "system",
        Language: "en",
        TimeZone: "UTC",
        EmailDigest: true,
        DateFormat: "yyyy-MM-dd");
}
