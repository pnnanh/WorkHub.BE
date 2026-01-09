using BuildingBlocks.Domain;
using SharedKernel.Domain.Enums;

namespace Meetings.Domain.Entities;

public sealed class ActionItem : Entity<Guid>
{
    public Guid MeetingId { get; private set; }
    public string Description { get; private set; } = null!;
    public Guid? AssignedToId { get; private set; }
    public DateTime? DueDate { get; private set; }
    public ActionItemStatus Status { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    private ActionItem() { } // EF Core

    internal ActionItem(
        Guid id,
        Guid meetingId,
        string description,
        Guid? assignedToId,
        DateTime? dueDate) : base(id)
    {
        MeetingId = meetingId;
        Description = description;
        AssignedToId = assignedToId;
        DueDate = dueDate;
        Status = ActionItemStatus.Open;
    }

    internal void UpdateStatus(ActionItemStatus status)
    {
        Status = status;
        if (status == ActionItemStatus.Completed)
        {
            CompletedAt = DateTime.UtcNow;
        }
    }

    internal void Assign(Guid userId)
    {
        AssignedToId = userId;
    }
}
