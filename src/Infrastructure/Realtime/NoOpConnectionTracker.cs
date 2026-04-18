using SharedKernel.Interfaces;

namespace Infrastructure.Realtime;

/// <summary>
/// In-memory no-op fallback for environments without Redis (tests/local minimal setups).
/// </summary>
public sealed class NoOpConnectionTracker : IConnectionTracker
{
    public Task AddConnectionAsync(string userId, string connectionId, CancellationToken ct = default)
        => Task.CompletedTask;

    public Task RemoveConnectionAsync(string userId, string connectionId, CancellationToken ct = default)
        => Task.CompletedTask;

    public Task<List<string>> GetConnectionsAsync(string userId, CancellationToken ct = default)
        => Task.FromResult(new List<string>());

    public Task<bool> IsUserOnlineAsync(string userId, CancellationToken ct = default)
        => Task.FromResult(false);

    public Task<Dictionary<string, bool>> GetOnlineStatusesAsync(IEnumerable<string> userIds, CancellationToken ct = default)
        => Task.FromResult(userIds
            .Where(static id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.Ordinal)
            .ToDictionary(static id => id, static _ => false, StringComparer.Ordinal));

    public Task<Dictionary<string, int>> GetOnlineUsersCountAsync(CancellationToken ct = default)
        => Task.FromResult(new Dictionary<string, int> { ["total"] = 0 });

    public Task<List<string>> GetAllOnlineUserIdsAsync(CancellationToken ct = default)
        => Task.FromResult(new List<string>());
}
