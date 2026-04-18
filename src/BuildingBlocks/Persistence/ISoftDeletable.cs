namespace BuildingBlocks.Persistence;

/// <summary>
/// Marker for entities that should be hidden by default when soft-deleted.
/// </summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; }
}
