namespace BuildingBlocks.Domain;

/// <summary>
/// Marker interface for domain events
/// </summary>
public interface IDomainEvent : MediatR.INotification
{
    Guid EventId { get; }
    DateTime OccurredOn { get; }
}

/// <summary>
/// Base record for all domain events
/// </summary>
public abstract record DomainEvent : IDomainEvent
{
    public Guid EventId { get; init; }
    public DateTime OccurredOn { get; init; }

    protected DomainEvent()
    {
        EventId = Guid.NewGuid();
        OccurredOn = DateTime.UtcNow;
    }
}
