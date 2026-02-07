namespace BuildingBlocks.Outbox;

/// <summary>
/// Configuration options for OutboxProcessor
/// PLAN A: Configurable via appsettings.json
/// </summary>
public sealed class OutboxOptions
{
    public const string SectionName = "OutboxProcessor";

    /// <summary>
    /// Number of messages to process per batch
    /// Default: 500
    /// </summary>
    public int BatchSize { get; set; } = 500;

    /// <summary>
    /// Maximum retry attempts before marking as poison
    /// Default: 5
    /// </summary>
    public int MaxRetryAttempts { get; set; } = 5;

    /// <summary>
    /// Processing interval in seconds (for Worker Service)
    /// Default: 10 seconds
    /// </summary>
    public int ProcessingIntervalSeconds { get; set; } = 10;

    /// <summary>
    /// Retention period for processed messages (in days)
    /// Default: 30 days
    /// </summary>
    public int CleanupRetentionDays { get; set; } = 30;

    /// <summary>
    /// Maximum degree of parallelism for processing messages
    /// Default: 10 (process up to 10 messages concurrently)
    /// </summary>
    public int MaxDegreeOfParallelism { get; set; } = 10;
}

