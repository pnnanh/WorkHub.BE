using BuildingBlocks.Domain;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace BuildingBlocks.Outbox;

/// <summary>
/// Publishes outbox messages as domain events through the internal event publisher abstraction
/// </summary>
public sealed class OutboxPublisher
{
    private readonly IEventPublisher _eventPublisher;
    private readonly ILogger<OutboxPublisher> _logger;

    public OutboxPublisher(IEventPublisher eventPublisher, ILogger<OutboxPublisher> logger)
    {
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    /// <summary>
    /// Deserialize and publish the outbox message
    /// </summary>
    public async Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        try
        {
            // Get the event type
            var eventType = Type.GetType(message.EventType);
            if (eventType is null)
            {
                throw new InvalidOperationException(
                    $"Event type '{message.EventType}' not found. Ensure the type is registered.");
            }

            // Deserialize the event data
            var domainEvent = JsonSerializer.Deserialize(message.EventData, eventType);
            if (domainEvent is null)
            {
                throw new InvalidOperationException(
                    $"Failed to deserialize event data for type '{message.EventType}'");
            }

            if (domainEvent is not IDomainEvent typedDomainEvent)
            {
                throw new InvalidOperationException(
                    $"Deserialized event '{message.EventType}' does not implement {nameof(IDomainEvent)}.");
            }

            // Publish through the internal abstraction
            await _eventPublisher.Publish(typedDomainEvent, cancellationToken);

            _logger.LogDebug(
                "Published outbox message {MessageId} of type {EventType}",
                message.Id,
                message.EventType);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to publish outbox message {MessageId}",
                message.Id);
            throw;
        }
    }
}
