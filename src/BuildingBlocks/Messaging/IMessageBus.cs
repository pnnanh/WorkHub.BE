namespace BuildingBlocks.Messaging;

/// <summary>
/// Interface for publishing messages to a message bus (RabbitMQ, Azure Service Bus, etc.)
/// </summary>
public interface IMessageBus
{
    /// <summary>
    /// Publish a message using the message type name as the routing key
    /// </summary>
    Task PublishAsync<T>(T message, CancellationToken cancellationToken = default) 
        where T : class;
    
    /// <summary>
    /// Publish a message with a specific routing key
    /// </summary>
    Task PublishAsync<T>(T message, string routingKey, CancellationToken cancellationToken = default) 
        where T : class;

    /// <summary>
    /// Publish a message with delay
    /// </summary>
    Task PublishWithDelayAsync<T>(T message, TimeSpan delay, CancellationToken cancellationToken = default)
        where T : class;
}
