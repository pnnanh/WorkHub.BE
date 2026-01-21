namespace BuildingBlocks.Idempotency;

/// <summary>
/// Service for tracking processed domain events to ensure idempotent consumer execution
/// PLAN B: Critical for preventing duplicate side effects (emails, notifications, etc.)
/// </summary>
public interface IIdempotencyStore
{
    /// <summary>
    /// Check if a message has already been processed
    /// </summary>
    /// <param name="messageId">Unique MessageId from OutboxMessage</param>
    /// <param name="handlerType">Optional: specific handler type for finer granularity</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if already processed, false otherwise</returns>
    Task<bool> HasProcessedAsync(Guid messageId, string? handlerType = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Mark a message as successfully processed
    /// </summary>
    /// <param name="messageId">Unique MessageId from OutboxMessage</param>
    /// <param name="handlerType">Optional: specific handler type</param>
    /// <param name="metadata">Optional: additional metadata (e.g., NotificationId sent)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    Task MarkAsProcessedAsync(Guid messageId, string? handlerType = null, string? metadata = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Mark a message as failed (for monitoring/retry logic)
    /// </summary>
    /// <param name="messageId">Unique MessageId from OutboxMessage</param>
    /// <param name="handlerType">Optional: specific handler type</param>
    /// <param name="error">Error message</param>
    /// <param name="cancellationToken">Cancellation token</param>
    Task MarkAsFailedAsync(Guid messageId, string? handlerType, string error, CancellationToken cancellationToken = default);
}
