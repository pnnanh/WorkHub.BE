using BuildingBlocks.Domain;

namespace Tasks.Domain.Entities;

public sealed class TaskLabel : Entity<Guid>
{
    public Guid TaskId { get; private set; }
    public string Name { get; private set; } = null!;
    public string? Color { get; private set; }

    private TaskLabel() { } // EF Core

    internal TaskLabel(
        Guid id,    
        Guid taskId,
        string name,
        string? color,
        DateTime utcNow) : base(id)
    {
        TaskId = taskId;
        Name = name;
        Color = color;
        CreatedAt = utcNow; // This sets the inherited property from Entity<TId>
    }
}
