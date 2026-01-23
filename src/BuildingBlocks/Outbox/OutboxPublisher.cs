using MediatR;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace BuildingBlocks.Outbox;

/// <summary>
/// Publishes outbox messages as domain events through MediatR
/// </summary>
public sealed class OutboxPublisher
{
    private readonly IPublisher _publisher;
    private readonly ILogger<OutboxPublisher> _logger;

    public OutboxPublisher(IPublisher publisher, ILogger<OutboxPublisher> logger)
    {
        _publisher = publisher;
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

            // Publish through MediatR
            await _publisher.Publish(domainEvent, cancellationToken);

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
