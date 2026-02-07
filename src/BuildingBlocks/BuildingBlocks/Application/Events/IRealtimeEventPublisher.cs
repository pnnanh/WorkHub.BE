namespace BuildingBlocks.Application.Events;

/// <summary>
/// Interface for publishing real-time events to clients
/// Implementation in Infrastructure/Presentation layer
/// This belongs to Application Layer as it defines the contract
/// </summary>
public interface IRealtimeEventPublisher
{
    Task PublishAsync<TEvent>(string topic, TEvent eventData, CancellationToken ct = default)
        where TEvent : class;
}
