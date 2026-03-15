namespace BuildingBlocks.Domain;

/// <summary>
/// Base class for all aggregate roots.
/// Includes a <see cref="RowVersion"/> concurrency token — mapped via
/// <c>ModelBuilderExtensions.ApplyRowVersionToAggregateRoots()</c> in each module DbContext.
/// </summary>
/// <typeparam name="TId">The type of the aggregate root identifier</typeparam>
public abstract class AggregateRoot<TId> : Entity<TId>, IAggregateRoot
    where TId : notnull
{
    private readonly List<IDomainEvent> _domainEvents = new();

    /// <summary>
    /// SQL Server rowversion — optimistic concurrency token.
    /// Set by the database on every INSERT/UPDATE; prevents silent lost updates.
    /// </summary>
    public byte[] RowVersion { get; private set; } = null!;

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected AggregateRoot()
    {
    }

    protected AggregateRoot(TId id) : base(id)
    {
    }

    protected void RaiseDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}

