namespace BuildingBlocks.Outbox;

/// <summary>
/// Represents a message that should be published to event handlers.
/// Used in the Transactional Outbox pattern to ensure reliable event delivery.
/// PLAN A: Infrastructure layer - production-ready implementation.
/// </summary>
public sealed class OutboxMessage
{
    /// <summary>
    /// Technical database ID (BIGINT IDENTITY for clustering efficiency)
    /// </summary>
    public long Id { get; private set; }
    
    /// <summary>
    /// Logical message ID for consumer idempotency (dedupe key)
    /// </summary>
    public Guid MessageId { get; private set; }
    
    /// <summary>
    /// Fully qualified type name of the aggregate that raised the event
    /// </summary>
    public string AggregateType { get; private set; } = null!;
    
    /// <summary>
    /// Business ID of the aggregate that raised the event
    /// </summary>
    public Guid AggregateId { get; private set; }
    
    /// <summary>
    /// Fully qualified type name of the domain event
    /// </summary>
    public string EventType { get; private set; } = null!;
    
    /// <summary>
    /// Serialized domain event data (JSON using System.Text.Json)
    /// </summary>
    public string EventData { get; private set; } = null!;
    
    /// <summary>
    /// Correlation ID for tracing end-to-end request flow
    /// </summary>
    public Guid? CorrelationId { get; private set; }
    
    /// <summary>
    /// Causation ID - previous message that triggered this event
    /// </summary>
    public Guid? CausationId { get; private set; }
    
    /// <summary>
    /// When the event was created (UTC)
    /// </summary>
    public DateTime CreatedOnUtc { get; private set; }
    
    /// <summary>
    /// When the event was processed and published (UTC)
    /// NULL = unprocessed
    /// </summary>
    public DateTime? ProcessedOnUtc { get; private set; }
    
    /// <summary>
    /// Error message if processing failed
    /// </summary>
    public string? Error { get; private set; }
    
    /// <summary>
    /// Number of retry attempts
    /// </summary>
    public int RetryCount { get; private set; }

    /// <summary>
    /// Processing priority. Higher values are processed before lower values within the same batch.
    /// Critical events (security, auth revocation) use <see cref="OutboxPriority.Critical"/>.
    /// </summary>
    public OutboxPriority Priority { get; private set; }

    private OutboxMessage() { } // EF Core constructor

    /// <summary>
    /// Create a new outbox message for a domain event
    /// </summary>
    public static OutboxMessage Create(
        string aggregateType,
        Guid aggregateId,
        string eventType,
        string eventData,
        Guid? correlationId,
        Guid? causationId,
        OutboxPriority priority = OutboxPriority.Normal)
    {
        return new OutboxMessage
        {
            MessageId = Guid.NewGuid(),
            AggregateType = aggregateType,
            AggregateId = aggregateId,
            EventType = eventType,
            EventData = eventData,
            CorrelationId = correlationId,
            CausationId = causationId,
            CreatedOnUtc = DateTime.UtcNow,
            ProcessedOnUtc = null,
            Error = null,
            RetryCount = 0,
            Priority = priority
        };
    }

    /// <summary>
    /// Mark the message as successfully processed
    /// </summary>
    public void MarkAsProcessed()
    {
        ProcessedOnUtc = DateTime.UtcNow;
        Error = null;
    }

    /// <summary>
    /// Mark the message as failed (will retry later)
    /// </summary>
    public void MarkAsFailed(string errorMessage)
    {
        Error = errorMessage;
        RetryCount++;
        ProcessedOnUtc = null; // Remains unprocessed for retry
    }

    /// <summary>
    /// Mark message as terminally failed to stop infinite re-processing loops.
    /// </summary>
    public void MarkAsPoisoned(string errorMessage)
    {
        Error = errorMessage;
        ProcessedOnUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Check if the message has been processed
    /// </summary>
    public bool IsProcessed => ProcessedOnUtc.HasValue;
}
