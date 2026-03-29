namespace BuildingBlocks.Domain;

/// <summary>
/// Backward-compatible adapter alias that delegates to the in-house event publisher.
/// </summary>
public sealed class DefaultEventPublisherAdapter : IEventPublisher
{
    private readonly CustomEventPublisher _publisher;

    public DefaultEventPublisherAdapter(CustomEventPublisher publisher)
    {
        _publisher = publisher;
    }

    public Task Publish(IDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        return _publisher.Publish(domainEvent, cancellationToken);
    }
}
