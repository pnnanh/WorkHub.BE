using SharedKernel.Domain.Enums;

namespace SharedKernel.Interfaces;

/// <summary>
/// Tracks per-user presence status (Online, Idle, DoNotDisturb, Offline).
/// Online/Offline is derived from connection state; Idle and DoNotDisturb are user-set.
/// </summary>
public interface IUserPresenceService
{
    /// <summary>Sets the explicit presence status for a user.</summary>
    Task SetStatusAsync(string userId, UserPresenceStatus status, CancellationToken ct = default);

    /// <summary>Gets the current presence status for a user.</summary>
    Task<UserPresenceStatus> GetStatusAsync(string userId, CancellationToken ct = default);

    /// <summary>Gets the current presence status for multiple users.</summary>
    Task<Dictionary<string, UserPresenceStatus>> GetStatusesAsync(
        IEnumerable<string> userIds,
        CancellationToken ct = default);
}
