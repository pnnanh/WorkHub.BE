namespace BuildingBlocks.Domain;

/// <summary>
/// Internal domain event publisher abstraction for mediator decoupling.
/// </summary>
public interface IEventPublisher
{
    Task Publish(IDomainEvent domainEvent, CancellationToken cancellationToken = default);
}
