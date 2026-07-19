using BuildingBlocks.Idempotency;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

/// <summary>
/// Implementation of idempotency store using Entity Framework Core
/// PLAN B: Prevents duplicate side effects in event consumers
/// </summary>
public sealed class IdempotencyStore : IIdempotencyStore
{
    private readonly DbContext _dbContext;

    public IdempotencyStore(DbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> HasProcessedAsync(
        Guid messageId,
        string? handlerType = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Set<ProcessedMessage>()
            .Where(x => x.MessageId == messageId && x.Error == null);

        if (!string.IsNullOrEmpty(handlerType))
        {
            query = query.Where(x => x.HandlerType == handlerType);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task MarkAsProcessedAsync(
        Guid messageId,
        string? handlerType = null,
        string? metadata = null,
        CancellationToken cancellationToken = default)
    {
        var processedMessage = ProcessedMessage.CreateSuccess(messageId, handlerType, metadata);

        _dbContext.Set<ProcessedMessage>().Add(processedMessage);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            // Another handler concurrently processed the same message — detach the conflicting entry
            // and treat this as a silent no-op. The message was already successfully processed.
            _dbContext.Entry(processedMessage).State = EntityState.Detached;
        }
    }

    public async Task MarkAsFailedAsync(
        Guid messageId,
        string? handlerType,
        string error,
        CancellationToken cancellationToken = default)
    {
        var processedMessage = ProcessedMessage.CreateFailure(messageId, handlerType, error);

        _dbContext.Set<ProcessedMessage>().Add(processedMessage);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex)
    {
        // PostgreSQL error code 23505 = unique_violation; SQL Server code 2627 / 2601
        var message = ex.InnerException?.Message ?? ex.Message;
        return message.Contains("23505", StringComparison.Ordinal)      // PostgreSQL
            || message.Contains("2627", StringComparison.Ordinal)       // SQL Server
            || message.Contains("2601", StringComparison.Ordinal)       // SQL Server
            || message.Contains("UNIQUE constraint", StringComparison.OrdinalIgnoreCase)  // SQLite
            || message.Contains("unique", StringComparison.OrdinalIgnoreCase);
    }
}
