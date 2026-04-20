using BuildingBlocks.Outbox;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

/// <summary>
/// Repository implementation for OutboxMessage
/// Uses centralized buildingblocks schema via OutboxDbContext.
/// </summary>
public sealed class OutboxRepository : IOutboxRepository
{
    private readonly OutboxDbContext _dbContext;

    public OutboxRepository(OutboxDbContext dbContext)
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
            .FromSqlInterpolated($@"
                SELECT TOP ({batchSize}) *
                FROM buildingblocks.OutboxMessages WITH (UPDLOCK, READPAST, ROWLOCK)
                WHERE ProcessedOnUtc IS NULL
                ORDER BY Priority DESC, CreatedOnUtc, AggregateId")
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

    public async Task MoveToDeadLetterAsync(OutboxMessage message, string error, CancellationToken cancellationToken = default)
    {
        var deadLetter = OutboxDeadLetter.FromOutboxMessage(message, error);

        _dbContext.Set<OutboxDeadLetter>().Add(deadLetter);
        _dbContext.Set<OutboxMessage>().Remove(message);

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



