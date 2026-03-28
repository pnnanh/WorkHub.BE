namespace BuildingBlocks.Domain;

/// <summary>
/// Base class for all entities with strongly-typed ID
/// </summary>
/// <typeparam name="TId">The type of the entity identifier</typeparam>
public abstract class Entity<TId> : IEquatable<Entity<TId>>
    where TId : notnull
{
    public TId Id { get; protected set; } = default!;
    
    public bool IsDeleted { get; protected set; }
    
    public DateTime? DeletedAt { get; protected set; }
    
    public DateTime CreatedAt { get; protected set; }
    
    public DateTime? UpdatedAt { get; protected set; }

    protected Entity()
    {
        CreatedAt = DateTime.UtcNow;
    }

    protected Entity(TId id) : this()
    {
        Id = id;
    }

    public void Delete(DateTime utcNow)
    {
        IsDeleted = true;
        DeletedAt = utcNow;
    }

    public void MarkAsUpdated(DateTime utcNow)
    {
        UpdatedAt = utcNow;
    }

    public bool Equals(Entity<TId>? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        return EqualityComparer<TId>.Default.Equals(Id, other.Id);
    }

    public override bool Equals(object? obj)
    {
        return obj is Entity<TId> entity && Equals(entity);
    }

    public override int GetHashCode()
    {
        return EqualityComparer<TId>.Default.GetHashCode(Id);
    }

    public static bool operator ==(Entity<TId>? left, Entity<TId>? right)
    {
        return Equals(left, right);
    }

    public static bool operator !=(Entity<TId>? left, Entity<TId>? right)
    {
        return !Equals(left, right);
    }
}
