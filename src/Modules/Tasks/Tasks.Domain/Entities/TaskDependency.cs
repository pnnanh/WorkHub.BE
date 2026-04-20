using BuildingBlocks.Domain;

namespace Tasks.Domain.Entities;

/// <summary>
/// Represents a blocking relationship between two tasks.
/// A task can be blocked by one or more other tasks (the "blockers").
/// The blocked task should not be started until all blockers are resolved.
/// </summary>
public sealed class TaskDependency : Entity<Guid>
{
    /// <summary>
    /// The task that is blocked.
    /// </summary>
    public Guid BlockedTaskId { get; private set; }

    /// <summary>
    /// The task that must be completed before the blocked task can proceed.
    /// </summary>
    public Guid BlockerTaskId { get; private set; }

    private TaskDependency() { } // EF Core

    public TaskDependency(Guid blockedTaskId, Guid blockerTaskId) : base(Guid.NewGuid())
    {
        BlockedTaskId = blockedTaskId;
        BlockerTaskId = blockerTaskId;
    }
}
