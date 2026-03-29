namespace BuildingBlocks.Domain;

/// <summary>
/// Handler interface for domain events
/// </summary>
/// <typeparam name="TDomainEvent">The type of domain event to handle</typeparam>
public interface IDomainEventHandler<in TDomainEvent>
    where TDomainEvent : IDomainEvent
{
    Task Handle(TDomainEvent notification, CancellationToken cancellationToken);
}
