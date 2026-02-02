namespace BuildingBlocks.ScheduledJobs;

/// <summary>
/// Represents a scheduled job that will be executed at a specific time.
/// This provides runtime job scheduling using the same pattern as Outbox.
/// </summary>
public sealed class ScheduledJob
{
    public Guid Id { get; private set; }
    
    /// <summary>
    /// Type of job to execute
    /// </summary>
    public required string JobType { get; set; }
    
    /// <summary>
    /// JSON payload containing job-specific data
    /// </summary>
    public required string Payload { get; set; }
    
    /// <summary>
    /// When the job should be executed
    /// </summary>
    public DateTime ScheduledAt { get; set; }
    
    /// <summary>
    /// When the job was created
    /// </summary>
    public DateTime CreatedAt { get; private set; }
    
    /// <summary>
    /// When the job started processing (null if not started)
    /// </summary>
    public DateTime? StartedAt { get; set; }
    
    /// <summary>
    /// When the job completed (null if not completed)
    /// </summary>
    public DateTime? CompletedAt { get; set; }
    
    /// <summary>
    /// Current status of the job
    /// </summary>
    public ScheduledJobStatus Status { get; set; }
    
    /// <summary>
    /// Number of retry attempts
    /// </summary>
    public int RetryCount { get; set; }
    
    /// <summary>
    /// Maximum retry attempts before marking as failed
    /// </summary>
    public int MaxRetries { get; set; } = 3;
    
    /// <summary>
    /// Error message if job failed
    /// </summary>
    public string? ErrorMessage { get; set; }
    
    /// <summary>
    /// Priority level (lower = higher priority)
    /// </summary>
    public int Priority { get; set; } = 100;
    
    /// <summary>
    /// Optional correlation ID for tracking related jobs
    /// </summary>
    public Guid? CorrelationId { get; set; }
    
    /// <summary>
    /// Optional reference to related entity (e.g., MeetingId, TaskId)
    /// </summary>
    public Guid? EntityId { get; set; }
    
    /// <summary>
    /// Type of related entity
    /// </summary>
    public string? EntityType { get; set; }

    public static ScheduledJob Create(
        string jobType,
        string payload,
        DateTime scheduledAt,
        ScheduledJobMetadata? metadata = null)
    {
        var effectiveMetadata = metadata ?? new ScheduledJobMetadata();

        return new ScheduledJob
        {
            Id = Guid.NewGuid(),
            JobType = jobType,
            Payload = payload,
            ScheduledAt = scheduledAt,
            CreatedAt = DateTime.UtcNow,
            Status = ScheduledJobStatus.Pending,
            Priority = effectiveMetadata.Priority,
            MaxRetries = effectiveMetadata.MaxRetries,
            CorrelationId = effectiveMetadata.CorrelationId,
            EntityId = effectiveMetadata.EntityId,
            EntityType = effectiveMetadata.EntityType
        };
    }

    public void MarkAsProcessing()
    {
        Status = ScheduledJobStatus.Processing;
        StartedAt = DateTime.UtcNow;
    }

    public void MarkAsCompleted()
    {
        Status = ScheduledJobStatus.Completed;
        CompletedAt = DateTime.UtcNow;
    }

    public void MarkAsFailed(string errorMessage)
    {
        RetryCount++;
        ErrorMessage = errorMessage;
        
        if (RetryCount >= MaxRetries)
        {
            Status = ScheduledJobStatus.Failed;
            CompletedAt = DateTime.UtcNow;
        }
        else
        {
            // Exponential backoff: 1min, 4min, 9min, etc.
            Status = ScheduledJobStatus.Pending;
            ScheduledAt = DateTime.UtcNow.AddMinutes(RetryCount * RetryCount);
        }
    }

    public void Cancel()
    {
        Status = ScheduledJobStatus.Cancelled;
        CompletedAt = DateTime.UtcNow;
    }
}

/// <summary>
/// Status of a scheduled job
/// </summary>
public enum ScheduledJobStatus
{
    Pending = 0,
    Processing = 1,
    Completed = 2,
    Failed = 3,
    Cancelled = 4
}

/// <summary>
/// Optional metadata for creating scheduled jobs
/// </summary>
public sealed record ScheduledJobMetadata(
    int Priority = 100,
    int MaxRetries = 3,
    Guid? CorrelationId = null,
    Guid? EntityId = null,
    string? EntityType = null);
