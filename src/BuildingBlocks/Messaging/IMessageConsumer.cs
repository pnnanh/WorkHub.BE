namespace BuildingBlocks.Messaging;

/// <summary>
/// Interface for consuming messages from a message bus
/// </summary>
/// <typeparam name="TMessage">Type of message to consume</typeparam>
public interface IMessageConsumer<in TMessage> where TMessage : class
{
    /// <summary>
    /// Handle a received message
    /// </summary>
    Task HandleAsync(TMessage message, CancellationToken cancellationToken = default);
}
