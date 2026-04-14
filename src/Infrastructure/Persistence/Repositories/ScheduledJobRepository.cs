using BuildingBlocks.Outbox;
using BuildingBlocks.ScheduledJobs;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

/// <summary>
/// Repository implementation for ScheduledJob
/// Uses centralized buildingblocks schema via OutboxDbContext.
/// </summary>
public sealed class ScheduledJobRepository : IScheduledJobRepository
{
    private readonly OutboxDbContext _dbContext;

    public ScheduledJobRepository(OutboxDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(ScheduledJob job, CancellationToken cancellationToken = default)
    {
        await _dbContext.ScheduledJobs.AddAsync(job, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task AddRangeAsync(IEnumerable<ScheduledJob> jobs, CancellationToken cancellationToken = default)
    {
        await _dbContext.ScheduledJobs.AddRangeAsync(jobs, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ScheduledJob>> GetDueJobsAsync(
        int batchSize,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        return await _dbContext.ScheduledJobs
            .Where(x => x.Status == ScheduledJobStatus.Pending && x.ScheduledAt <= now)
            .OrderBy(x => x.Priority)
            .ThenBy(x => x.ScheduledAt)
            .Take(batchSize)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task UpdateAsync(ScheduledJob job, CancellationToken cancellationToken = default)
    {
        var trackedEntry = _dbContext.ChangeTracker
            .Entries<ScheduledJob>()
            .FirstOrDefault(entry => entry.Entity.Id == job.Id);

        if (trackedEntry is not null)
        {
            trackedEntry.CurrentValues.SetValues(job);
        }
        else
        {
            _dbContext.ScheduledJobs.Update(job);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ScheduledJob?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ScheduledJobs
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<ScheduledJob>> GetByEntityAsync(
        string entityType,
        Guid entityId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.ScheduledJobs
            .Where(x => x.EntityType == entityType && x.EntityId == entityId)
            .OrderByDescending(x => x.CreatedAt)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task CancelByEntityAsync(
        string entityType,
        Guid entityId,
        CancellationToken cancellationToken = default)
    {
        var jobs = await _dbContext.ScheduledJobs
            .Where(x => x.EntityType == entityType && x.EntityId == entityId && x.Status == ScheduledJobStatus.Pending)
            .ToListAsync(cancellationToken);

        if (jobs.Count == 0)
        {
            return;
        }

        foreach (var job in jobs)
        {
            job.Cancel();
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> DeleteCompletedBeforeAsync(DateTime cutoffDate, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ScheduledJobs
            .Where(x => x.CompletedAt != null && x.CompletedAt < cutoffDate)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<ScheduledJobStatistics> GetStatisticsAsync(CancellationToken cancellationToken = default)
    {
        var pending = await _dbContext.ScheduledJobs.CountAsync(x => x.Status == ScheduledJobStatus.Pending, cancellationToken);
        var processing = await _dbContext.ScheduledJobs.CountAsync(x => x.Status == ScheduledJobStatus.Processing, cancellationToken);
        var completed = await _dbContext.ScheduledJobs.CountAsync(x => x.Status == ScheduledJobStatus.Completed, cancellationToken);
        var failed = await _dbContext.ScheduledJobs.CountAsync(x => x.Status == ScheduledJobStatus.Failed, cancellationToken);
        var cancelled = await _dbContext.ScheduledJobs.CountAsync(x => x.Status == ScheduledJobStatus.Cancelled, cancellationToken);

        return new ScheduledJobStatistics(pending, processing, completed, failed, cancelled);
    }
}
