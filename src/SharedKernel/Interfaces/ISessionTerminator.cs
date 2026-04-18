namespace SharedKernel.Interfaces;

/// <summary>
/// Terminates all active sessions (WebSocket connections) for a user.
/// Called when user deactivates, password changes, or token is revoked.
/// </summary>
public interface ISessionTerminator
{
    /// <summary>
    /// Terminates all active sessions for a user and sends disconnect message.
    /// </summary>
    Task TerminateUserSessionsAsync(Guid userId, string reason, CancellationToken cancellationToken = default);
}
