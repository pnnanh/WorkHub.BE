using BuildingBlocks.Outbox;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

/// <summary>
/// Repository implementation for OutboxMessage
/// PLAN A: Accesses shared buildingblocks.OutboxMessages table via any module DbContext
/// Note: All module DbContexts have access to the same OutboxMessages table
/// </summary>
public sealed class OutboxRepository : IOutboxRepository
{
    private readonly DbContext _dbContext;

    public OutboxRepository(DbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>
    /// Get unprocessed messages in batches, ordered for processing
    /// </summary>
    public async Task<List<OutboxMessage>> GetUnprocessedAsync(
        int batchSize, 
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<OutboxMessage>()
            .Where(x => x.ProcessedOnUtc == null)
            .OrderBy(x => x.CreatedOnUtc)      // Oldest first (FIFO)
            .ThenBy(x => x.AggregateId)        // Preserve per-aggregate ordering
            .Take(batchSize)
            .AsNoTracking()                    // Read-only for performance
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Update a message (attach and mark as modified)
    /// </summary>
    public async Task UpdateAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        _dbContext.Set<OutboxMessage>().Update(message);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Delete processed messages older than retention days
    /// Returns count of deleted rows
    /// </summary>
    public async Task<int> DeleteProcessedOlderThanAsync(
        int retentionDays, 
        CancellationToken cancellationToken = default)
    {
        var cutoffDate = DateTime.UtcNow.AddDays(-retentionDays);
        
        return await _dbContext.Set<OutboxMessage>()
            .Where(x => x.ProcessedOnUtc != null && x.ProcessedOnUtc < cutoffDate)
            .ExecuteDeleteAsync(cancellationToken);
    }
}


