using BuildingBlocks.Messaging;
using BuildingBlocks.Domain;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace Infrastructure.Messaging;

/// <summary>
/// Publishes domain events to RabbitMQ for cross-service communication
/// </summary>
public interface IDomainEventPublisher
{
    Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken ct = default)
        where TEvent : IDomainEvent;

    Task PublishBatchAsync<TEvent>(IEnumerable<TEvent> domainEvents, CancellationToken ct = default)
        where TEvent : IDomainEvent;
}

/// <summary>
/// RabbitMQ-based domain event publisher
/// Converts domain events to integration events and publishes to message bus
/// </summary>
public sealed class RabbitMqDomainEventPublisher : IDomainEventPublisher
{
    private readonly IMessageBus _messageBus;
    private readonly ILogger<RabbitMqDomainEventPublisher> _logger;

    public RabbitMqDomainEventPublisher(
        IMessageBus messageBus,
        ILogger<RabbitMqDomainEventPublisher> logger)
    {
        _messageBus = messageBus;
        _logger = logger;
    }

    public async Task PublishAsync<TEvent>(
        TEvent domainEvent,
        CancellationToken ct = default)
        where TEvent : IDomainEvent
    {
        try
        {
            // Convert to integration event (simple wrapper)
            var integrationEvent = new
            {
                EventId = Guid.NewGuid(),
                EventType = typeof(TEvent).AssemblyQualifiedName!,
                Timestamp = DateTime.UtcNow,
                Data = domainEvent
            };

            // Determine routing key
            var routingKey = GetRoutingKey<TEvent>();

            // Publish to RabbitMQ
            var json = JsonSerializer.Serialize(integrationEvent);
            await _messageBus.PublishAsync(json, routingKey, ct);

            _logger.LogInformation(
                "Published domain event {EventType} to RabbitMQ with routing key {RoutingKey}",
                typeof(TEvent).Name,
                routingKey);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to publish domain event {EventType} to RabbitMQ",
                typeof(TEvent).Name);
            throw;
        }
    }

    public async Task PublishBatchAsync<TEvent>(
        IEnumerable<TEvent> domainEvents,
        CancellationToken ct = default)
        where TEvent : IDomainEvent
    {
        var tasks = domainEvents.Select(e => PublishAsync(e, ct));
        await Task.WhenAll(tasks);

        _logger.LogInformation(
            "Published batch of {Count} domain events of type {EventType}",
            domainEvents.Count(),
            typeof(TEvent).Name);
    }

    /// <summary>
    /// Generates routing key from event type name
    /// Example: TaskCreatedDomainEvent -> task.created
    /// </summary>
    private static string GetRoutingKey<TEvent>() where TEvent : IDomainEvent
    {
        var eventName = typeof(TEvent).Name;

        // Remove "DomainEvent" suffix
        if (eventName.EndsWith("DomainEvent"))
        {
            eventName = eventName[..^11]; // Remove last 11 characters
        }

        // Convert PascalCase to kebab-case
        // TaskCreated -> task.created
        var routingKey = string.Concat(
            eventName.Select((c, i) =>
                i > 0 && char.IsUpper(c)
                    ? "." + char.ToLower(c)
                    : char.ToLower(c).ToString()
            ));

        return routingKey;
    }
}

