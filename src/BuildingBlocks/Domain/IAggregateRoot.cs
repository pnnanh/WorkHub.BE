namespace BuildingBlocks.Domain;

/// <summary>
/// Interface for aggregate roots
/// Used by OutboxInterceptor to identify aggregates with domain events
/// </summary>
public interface IAggregateRoot
{
    IReadOnlyCollection<IDomainEvent> DomainEvents { get; }
    void ClearDomainEvents();
}
