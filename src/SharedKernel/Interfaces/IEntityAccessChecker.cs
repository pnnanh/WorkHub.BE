namespace SharedKernel.Interfaces;

/// <summary>
/// Validates whether a user can access a specific entity.
/// Used for context-based file access control.
/// Each module registers its own entity type handler.
/// </summary>
public interface IEntityAccessChecker
{
    /// <summary>
    /// Checks if userId can access the entity identified by (entityType, entityId).
    /// Returns false for unknown entity types (fail closed).
    /// </summary>
    Task<bool> CanAccessEntityAsync(
        Guid userId,
        string entityType,
        Guid entityId,
        CancellationToken cancellationToken);
}
