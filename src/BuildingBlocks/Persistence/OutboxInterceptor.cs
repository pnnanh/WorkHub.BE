using BuildingBlocks.Domain;
using BuildingBlocks.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Text.Json;

namespace BuildingBlocks.Persistence;

/// <summary>
/// EF Core interceptor that captures domain events and converts them to OutboxMessages
/// PLAN A: Ensures transactional consistency (domain changes + outbox in same transaction)
/// </summary>
public sealed class OutboxInterceptor : SaveChangesInterceptor
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        var dbContext = eventData.Context;
        if (dbContext is null)
            return base.SavingChangesAsync(eventData, result, cancellationToken);

        ConvertDomainEventsToOutboxMessages(dbContext);
        
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void ConvertDomainEventsToOutboxMessages(DbContext dbContext)
    {
        // Find all aggregates with pending domain events
        var aggregates = dbContext.ChangeTracker
            .Entries()
            .Where(x => x.Entity is IAggregateRoot)
            .Select(x => x.Entity)
            .Cast<IAggregateRoot>()
            .Where(x => x.DomainEvents.Any())
            .ToList();

        if (!aggregates.Any())
            return;

        var correlationId = GetCorrelationId();
        
        foreach (var aggregate in aggregates)
        {
            var events = aggregate.DomainEvents.ToList();
            aggregate.ClearDomainEvents();

            foreach (var domainEvent in events)
            {
                var outboxMessage = OutboxMessage.Create(
                    aggregateType: aggregate.GetType().FullName!,
                    aggregateId: GetAggregateId(aggregate),
                    eventType: domainEvent.GetType().FullName!,
                    eventData: JsonSerializer.Serialize(domainEvent, domainEvent.GetType(), JsonOptions),
                    correlationId: correlationId,
                    causationId: null // Can be populated from event metadata if needed
                );

                // Add to the same DbContext (will be in same transaction)
                dbContext.Set<OutboxMessage>().Add(outboxMessage);
            }
        }
    }

    private static Guid GetAggregateId(IAggregateRoot aggregate)
    {
        // Try to get Id property via reflection
        var idProperty = aggregate.GetType().GetProperty("Id");
        if (idProperty is null)
            throw new InvalidOperationException($"Aggregate {aggregate.GetType()} does not have an Id property");

        var idValue = idProperty.GetValue(aggregate);
        
        return idValue switch
        {
            Guid guid => guid,
            // Handle strongly-typed IDs (e.g., TaskId, MeetingId)
            _ when idValue?.GetType().GetProperty("Value") is { } valueProp 
                => (Guid)valueProp.GetValue(idValue)!,
            _ => throw new InvalidOperationException(
                $"Cannot extract Guid from aggregate {aggregate.GetType()}. Id type: {idValue?.GetType()}")
        };
    }

    private static Guid? GetCorrelationId()
    {
        // TODO: Implement correlation ID propagation
        // Options:
        // 1. IHttpContextAccessor ? extract from headers (X-Correlation-Id)
        // 2. AsyncLocal<Guid?> ambient context
        // 3. Scoped service holding request context
        
        // For now, generate new correlation ID per request
        return Guid.NewGuid();
    }
}
