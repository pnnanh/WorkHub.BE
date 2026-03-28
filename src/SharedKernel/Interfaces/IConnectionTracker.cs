namespace SharedKernel.Interfaces;

/// <summary>
/// Interface for tracking SignalR connections per user.
/// Defined in SharedKernel so API layers can depend on this abstraction
/// without referencing Infrastructure directly.
/// </summary>
public interface IConnectionTracker
{
    Task AddConnectionAsync(string userId, string connectionId, CancellationToken ct = default);
    Task RemoveConnectionAsync(string userId, string connectionId, CancellationToken ct = default);
    Task<List<string>> GetConnectionsAsync(string userId, CancellationToken ct = default);
    Task<bool> IsUserOnlineAsync(string userId, CancellationToken ct = default);
    Task<Dictionary<string, bool>> GetOnlineStatusesAsync(IEnumerable<string> userIds, CancellationToken ct = default);
    Task<Dictionary<string, int>> GetOnlineUsersCountAsync(CancellationToken ct = default);
    Task<List<string>> GetAllOnlineUserIdsAsync(CancellationToken ct = default);
}
