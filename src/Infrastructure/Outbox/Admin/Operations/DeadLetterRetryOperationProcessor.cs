using BuildingBlocks.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Outbox.Admin.Operations;

public sealed class DeadLetterRetryOperationProcessor
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IDeadLetterRetryOperationTracker _tracker;
    private readonly ILogger<DeadLetterRetryOperationProcessor> _logger;

    public DeadLetterRetryOperationProcessor(
        IServiceScopeFactory scopeFactory,
        IDeadLetterRetryOperationTracker tracker,
        ILogger<DeadLetterRetryOperationProcessor> logger)
    {
        _scopeFactory = scopeFactory;
        _tracker = tracker;
        _logger = logger;
    }

    public async Task StartAsync(
        Guid operationId,
        Guid? tenantId,
        int maxConcurrency,
        int batchSize,
        CancellationToken cancellationToken)
    {
        _tracker.MarkRunning(operationId);

        try
        {
            var deadLetterIds = await LoadDeadLetterIdsAsync(tenantId, batchSize, cancellationToken);
            using var semaphore = new SemaphoreSlim(maxConcurrency, maxConcurrency);

            var tasks = deadLetterIds.Select(async deadLetterId =>
            {
                await semaphore.WaitAsync(cancellationToken);
                try
                {
                    var moved = await RetrySingleDeadLetterAsync(deadLetterId, cancellationToken);
                    if (moved)
                    {
                        _tracker.MarkItemSucceeded(operationId);
                    }
                    else
                    {
                        _tracker.MarkItemFailed(operationId);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Dead-letter retry failed for {DeadLetterId}", deadLetterId);
                    _tracker.MarkItemFailed(operationId);
                }
                finally
                {
                    semaphore.Release();
                }
            });

            await Task.WhenAll(tasks);
            _tracker.MarkCompleted(operationId);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Dead-letter retry operation {OperationId} failed", operationId);
            _tracker.MarkFailed(operationId, ex.Message);
        }
    }

    private async Task<List<long>> LoadDeadLetterIdsAsync(
        Guid? tenantId,
        int batchSize,
        CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OutboxDbContext>();

        var query = dbContext.OutboxDeadLetters
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .AsQueryable();

        if (tenantId.HasValue)
        {
            // Tenant-scoped retries map tenant to AggregateId.
            query = query.Where(x => x.AggregateId == tenantId.Value);
        }

        return await query
            .Take(batchSize)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    private async Task<bool> RetrySingleDeadLetterAsync(long deadLetterId, CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OutboxDbContext>();

        var deadLetter = await dbContext.OutboxDeadLetters
            .FirstOrDefaultAsync(x => x.Id == deadLetterId, cancellationToken);

        if (deadLetter is null)
        {
            return false;
        }

        var outboxMessage = OutboxMessage.Create(
            deadLetter.AggregateType,
            deadLetter.AggregateId,
            deadLetter.EventType,
            deadLetter.EventData,
            deadLetter.CorrelationId,
            deadLetter.CausationId);

        dbContext.OutboxMessages.Add(outboxMessage);
        dbContext.OutboxDeadLetters.Remove(deadLetter);
        await dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }
}
