namespace BuildingBlocks.ScheduledJobs;

/// <summary>
/// Configuration options for scheduled job processing
/// </summary>
public sealed class ScheduledJobOptions
{
    public const string SectionName = "ScheduledJobs";

    /// <summary>
    /// Interval in seconds between scheduled job processing cycles
    /// </summary>
    public int ProcessingIntervalSeconds { get; set; } = 30;

    /// <summary>
    /// Maximum number of scheduled jobs to process per batch
    /// </summary>
    public int BatchSize { get; set; } = 50;

    /// <summary>
    /// Number of days to retain completed jobs before cleanup
    /// </summary>
    public int CleanupRetentionDays { get; set; } = 7;

    /// <summary>
    /// Default max retry attempts for jobs
    /// </summary>
    public int DefaultMaxRetries { get; set; } = 3;
}
