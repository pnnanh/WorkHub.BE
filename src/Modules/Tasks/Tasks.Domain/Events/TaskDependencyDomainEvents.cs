using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

/// <summary>
/// Raised when a task gains a blocker dependency.
/// </summary>
public sealed record TaskBlockerAddedDomainEvent(
    Guid TaskId,
    Guid BlockerTaskId) : DomainEvent;

/// <summary>
/// Raised when a blocker dependency is removed from a task.
/// </summary>
public sealed record TaskBlockerRemovedDomainEvent(
    Guid TaskId,
    Guid BlockerTaskId) : DomainEvent;
