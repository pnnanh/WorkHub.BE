using BuildingBlocks.Domain;
using BuildingBlocks.Outbox;
using BuildingBlocks.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;
using System.Diagnostics;
using System.Text.Json;

namespace BuildingBlocks.Persistence;

/// <summary>
/// EF Core interceptor that captures domain events and converts them to OutboxMessages
/// and persists them into the centralized OutboxDbContext within the SAME database transaction.
/// </summary>
public sealed class OutboxInterceptor : SaveChangesInterceptor
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private readonly IDbContextFactory<OutboxDbContext> _outboxDbContextFactory;

    public OutboxInterceptor(IDbContextFactory<OutboxDbContext> outboxDbContextFactory)
    {
        _outboxDbContextFactory = outboxDbContextFactory;
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        var dbContext = eventData.Context;
        if (dbContext is null)
            return await base.SavingChangesAsync(eventData, result, cancellationToken);

        var outboxMessages = ConvertDomainEventsToOutboxMessages(dbContext);
        if (outboxMessages.Count == 0)
            return await base.SavingChangesAsync(eventData, result, cancellationToken);

        // Persist Outbox messages using centralized OutboxDbContext with shared transaction
        await PersistOutboxMessagesAsync(dbContext, outboxMessages, cancellationToken);

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private List<OutboxMessage> ConvertDomainEventsToOutboxMessages(DbContext dbContext)
    {
        var aggregates = dbContext.ChangeTracker
            .Entries()
            .Where(x => x.Entity is IAggregateRoot)
            .Select(x => x.Entity)
            .Cast<IAggregateRoot>()
            .Where(x => x.DomainEvents.Any())
            .ToList();

        if (!aggregates.Any())
            return new List<OutboxMessage>();

        var correlationId = GetCorrelationId();
        var outboxMessages = new List<OutboxMessage>();

        foreach (var aggregate in aggregates)
        {
            var events = aggregate.DomainEvents.ToList();
            aggregate.ClearDomainEvents();

            foreach (var domainEvent in events)
            {
                var priority = domainEvent is ICriticalDomainEvent
                    ? OutboxPriority.Critical
                    : domainEvent is IHighPriorityDomainEvent
                        ? OutboxPriority.High
                        : OutboxPriority.Normal;

                var outboxMessage = OutboxMessage.Create(
                    aggregateType: aggregate.GetType().FullName!,
                    aggregateId: GetAggregateId(aggregate),
                    eventType: domainEvent.GetType().FullName!,
                    eventData: JsonSerializer.Serialize(domainEvent, domainEvent.GetType(), JsonOptions),
                    correlationId: correlationId,
                    causationId: null,
                    priority: priority
                );

                outboxMessages.Add(outboxMessage);
            }
        }

        return outboxMessages;
    }

    private async Task PersistOutboxMessagesAsync(DbContext moduleDbContext, List<OutboxMessage> messages, CancellationToken cancellationToken)
    {
        var currentTx = moduleDbContext.Database.CurrentTransaction;

        if (currentTx is not null)
        {
            // Shared-transaction path: outbox write joins the module's transaction.
            // UseTransaction disables EF's retry strategy on the outbox context, so transient-failure
            // retry is deferred to the module DbContext's own EnableRetryOnFailure execution strategy.
            await using var outboxContext = await _outboxDbContextFactory.CreateDbContextAsync(cancellationToken);
            outboxContext.Database.UseTransaction(currentTx.GetDbTransaction());
            await outboxContext.Set<OutboxMessage>().AddRangeAsync(messages, cancellationToken);
            await outboxContext.SaveChangesAsync(cancellationToken);
        }
        else
        {
            // No shared transaction: explicitly engage the outbox context's execution strategy
            // (configured with EnableRetryOnFailure on the factory) so transient SQL failures
            // are retried up to the configured maxRetryCount before bubbling up.
            await using var outboxContext = await _outboxDbContextFactory.CreateDbContextAsync(cancellationToken);
            var strategy = outboxContext.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                outboxContext.ChangeTracker.Clear();
                await outboxContext.Set<OutboxMessage>().AddRangeAsync(messages, cancellationToken);
                await outboxContext.SaveChangesAsync(cancellationToken);
            });
        }
    }

    private static Guid GetAggregateId(IAggregateRoot aggregate)
    {
        var idProperty = aggregate.GetType().GetProperty("Id");
        if (idProperty is null)
            throw new InvalidOperationException(ErrorCodes.OutboxAggregateIdMissing);

        var idValue = idProperty.GetValue(aggregate);

        return idValue switch
        {
            Guid guid => guid,
            _ when idValue?.GetType().GetProperty("Value") is { } valueProp
                => (Guid)valueProp.GetValue(idValue)!,
            _ => throw new InvalidOperationException(
                ErrorCodes.OutboxAggregateIdUnsupportedType)
        };
    }

    private static Guid? GetCorrelationId()
    {
        // Read correlation ID from the current Activity — populated by UseCorrelationId() middleware
        // and propagated via W3C traceparent / baggage headers across services.
        var activity = Activity.Current;
        if (activity is not null)
        {
            // Prefer an explicit baggage item set by the correlation-ID middleware
            var baggage = activity.GetBaggageItem("correlation-id");
            if (Guid.TryParse(baggage, out var baggageGuid))
                return baggageGuid;

            // Fall back to the W3C trace ID converted to Guid (remove dashes/padding)
            if (Guid.TryParse(activity.TraceId.ToString().Replace("-", "").PadRight(32, '0')[..32], out var traceGuid))
                return traceGuid;
        }

        // Last resort: generate a new correlation ID for background / non-HTTP contexts
        return Guid.NewGuid();
    }
}
