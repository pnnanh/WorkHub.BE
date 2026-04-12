namespace BuildingBlocks.Outbox;

/// <summary>
/// Repository interface for managing outbox messages
/// PLAN A: Infrastructure layer - production-ready contract
/// </summary>
public interface IOutboxRepository
{
    /// <summary>
    /// Get unprocessed messages in batches, ordered by CreatedOnUtc then AggregateId
    /// </summary>
    Task<List<OutboxMessage>> GetUnprocessedAsync(int batchSize, CancellationToken cancellationToken = default);

    /// <summary>
    /// Update a message (mark as processed or failed)
    /// </summary>
    Task UpdateAsync(OutboxMessage message, CancellationToken cancellationToken = default);

    /// <summary>
    /// Move a poison message to dead-letter storage and remove it from the active outbox queue.
    /// </summary>
    Task MoveToDeadLetterAsync(OutboxMessage message, string error, CancellationToken cancellationToken = default);

    /// <summary>
    /// Delete processed messages older than specified days (cleanup retention policy)
    /// </summary>
    Task<int> DeleteProcessedOlderThanAsync(int retentionDays, CancellationToken cancellationToken = default);
}
