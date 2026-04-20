using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

/// <summary>
/// Raised when a task is soft-deleted.
/// </summary>
public sealed record TaskDeletedDomainEvent(
    Guid TaskId,
    Guid DeletedByUserId) : DomainEvent;
