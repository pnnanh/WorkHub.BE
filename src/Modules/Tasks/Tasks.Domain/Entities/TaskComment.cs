using BuildingBlocks.Domain;

namespace Tasks.Domain.Entities;

public sealed class TaskComment : Entity<Guid>
{
    public Guid TaskId { get; private set; }
    public Guid UserId { get; private set; }
    public string Content { get; private set; } = string.Empty;
    public new DateTime CreatedAt { get; private set; }
    public DateTime? EditedAt { get; private set; }
    public bool IsEdited { get; private set; }
    public new DateTime? DeletedAt { get; private set; }

    private TaskComment() { } // EF Core

    internal TaskComment(
        Guid id,
        Guid taskId,
        Guid userId,
        string content,
        DateTime createdAt) : base(id)
    {
        TaskId = taskId;
        UserId = userId;
        Content = content;
        CreatedAt = createdAt;
    }

    internal void Edit(string newContent, DateTime utcNow)
    {
        Content = newContent;
        EditedAt = utcNow;
        IsEdited = true;
    }

    internal new void Delete(DateTime utcNow)
    {
        DeletedAt = utcNow;
    }
}
