using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;

namespace Infrastructure.Realtime;

/// <summary>
/// No-op fallback for environments without Redis.
/// All users appear Offline.
/// </summary>
public sealed class NoOpUserPresenceService : IUserPresenceService
{
    public Task SetStatusAsync(string userId, UserPresenceStatus status, CancellationToken ct = default)
        => Task.CompletedTask;

    public Task<UserPresenceStatus> GetStatusAsync(string userId, CancellationToken ct = default)
        => Task.FromResult(UserPresenceStatus.Offline);

    public Task<Dictionary<string, UserPresenceStatus>> GetStatusesAsync(
        IEnumerable<string> userIds,
        CancellationToken ct = default)
        => Task.FromResult(
            userIds
                .Where(static id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.Ordinal)
                .ToDictionary(
                    static id => id,
                    static _ => UserPresenceStatus.Offline,
                    StringComparer.Ordinal));
}
