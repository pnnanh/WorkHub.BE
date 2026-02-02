using System.Text.Json;
using BuildingBlocks.ScheduledJobs;

namespace Infrastructure.BackgroundJobs;

/// <summary>
/// Service interface for scheduling jobs at runtime.
/// Used by API/Application layers to schedule jobs that will be processed by Worker Service.
/// </summary>
public interface IJobSchedulingService
{
    /// <summary>
    /// Schedule a job to run at a specific time
    /// </summary>
    Task<Guid> ScheduleAsync<TPayload>(
        string jobType,
        TPayload payload,
        DateTime scheduledAt,
        int priority = 100,
        Guid? entityId = null,
        string? entityType = null,
        CancellationToken cancellationToken = default) where TPayload : class;

    /// <summary>
    /// Schedule a job to run after a delay
    /// </summary>
    Task<Guid> ScheduleAfterAsync<TPayload>(
        string jobType,
        TPayload payload,
        TimeSpan delay,
        int priority = 100,
        Guid? entityId = null,
        string? entityType = null,
        CancellationToken cancellationToken = default) where TPayload : class;

    /// <summary>
    /// Cancel a scheduled job
    /// </summary>
    Task CancelAsync(Guid jobId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cancel all jobs for a specific entity
    /// </summary>
    Task CancelForEntityAsync(
        string entityType,
        Guid entityId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Default implementation of job scheduling service
/// </summary>
public sealed class JobSchedulingService : IJobSchedulingService
{
    private readonly IScheduledJobRepository _repository;

    public JobSchedulingService(IScheduledJobRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public async Task<Guid> ScheduleAsync<TPayload>(
        string jobType,
        TPayload payload,
        DateTime scheduledAt,
        int priority = 100,
        Guid? entityId = null,
        string? entityType = null,
        CancellationToken cancellationToken = default) where TPayload : class
    {
        var job = ScheduledJob.Create(
            jobType: jobType,
            payload: JsonSerializer.Serialize(payload),
            scheduledAt: scheduledAt,
            metadata: new ScheduledJobMetadata(
                Priority: priority,
                EntityId: entityId,
                EntityType: entityType));

        await _repository.AddAsync(job, cancellationToken);

        return job.Id;
    }

    public Task<Guid> ScheduleAfterAsync<TPayload>(
        string jobType,
        TPayload payload,
        TimeSpan delay,
        int priority = 100,
        Guid? entityId = null,
        string? entityType = null,
        CancellationToken cancellationToken = default) where TPayload : class
    {
        return ScheduleAsync(
            jobType,
            payload,
            DateTime.UtcNow.Add(delay),
            priority,
            entityId,
            entityType,
            cancellationToken);
    }

    public async Task CancelAsync(Guid jobId, CancellationToken cancellationToken = default)
    {
        var job = await _repository.GetByIdAsync(jobId, cancellationToken);
        if (job != null && job.Status == ScheduledJobStatus.Pending)
        {
            job.Cancel();
            await _repository.UpdateAsync(job, cancellationToken);
        }
    }

    public Task CancelForEntityAsync(
        string entityType,
        Guid entityId,
        CancellationToken cancellationToken = default)
    {
        return _repository.CancelByEntityAsync(entityType, entityId, cancellationToken);
    }
}
