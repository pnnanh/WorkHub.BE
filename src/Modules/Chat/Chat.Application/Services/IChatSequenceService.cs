namespace Chat.Application.Services;

/// <summary>
/// Provides per-room monotonically increasing sequence numbers for chat messages.
/// Sequence numbers enable clients to detect gaps and sort messages without relying on timestamps,
/// which are not guaranteed to be unique or monotonic across nodes.
/// </summary>
public interface IChatSequenceService
{
    /// <summary>
    /// Atomically increment and return the next sequence number for the given room.
    /// Guaranteed to be unique and monotonically increasing per room.
    /// </summary>
    Task<long> NextSequenceAsync(Guid roomId, CancellationToken cancellationToken = default);
}
