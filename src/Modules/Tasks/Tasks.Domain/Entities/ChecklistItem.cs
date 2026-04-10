using BuildingBlocks.Domain;

namespace Tasks.Domain.Entities;

public sealed class ChecklistItem : Entity<Guid>
{
    public Guid TaskId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public bool IsCompleted { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public Guid? CompletedBy { get; private set; }
    public int Order { get; private set; }
    public new DateTime CreatedAt { get; private set; }

    private ChecklistItem() { } // EF Core

    internal ChecklistItem(
        Guid id,
        Guid taskId,
        string description,
        int order,
        DateTime createdAt) : base(id)
    {
        TaskId = taskId;
        Description = description;
        Order = order;
        CreatedAt = createdAt;
        IsCompleted = false;
    }

    internal void Toggle(Guid userId, DateTime utcNow)
    {
        if (IsCompleted)
        {
            IsCompleted = false;
            CompletedAt = null;
            CompletedBy = null;
        }
        else
        {
            IsCompleted = true;
            CompletedAt = utcNow;
            CompletedBy = userId;
        }
    }

    internal void SetOrder(int order)
    {
        Order = order;
    }
}
