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
            .Where(x => x.MessageId == messageId);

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
        await _dbContext.SaveChangesAsync(cancellationToken);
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
}
