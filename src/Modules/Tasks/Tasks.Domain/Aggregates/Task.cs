using BuildingBlocks.Domain;
using BuildingBlocks.Result;
using Tasks.Domain.Entities;
using Tasks.Domain.Events;
using Tasks.Domain.ValueObjects;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;

namespace Tasks.Domain.Aggregates;

public sealed class Task : AggregateRoot<TaskId>
{
    private readonly List<TaskComment> _comments = new();
    private readonly List<ChecklistItem> _checklistItems = new();

    public Guid OrganizationId { get; private set; }
    public Guid? TeamId { get; private set; }
    public TaskTitle Title { get; private set; } = null!;
    public string? Description { get; private set; }
    public TaskStatusEnum Status { get; private set; }
    public TaskPriorityEnum Priority { get; private set; }
    public Guid CreatorId { get; private set; }
    public Guid? AssigneeId { get; private set; }
    public DateTime? DueDate { get; private set; }
    public DateTime? ReminderAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public IReadOnlyCollection<TaskComment> Comments => _comments.AsReadOnly();
    public IReadOnlyCollection<ChecklistItem> ChecklistItems => _checklistItems.AsReadOnly();

    private Task() { } // EF Core

    private Task(
        TaskId id,
        Guid organizationId,
        Guid? teamId,
        TaskTitle title,
        string? description,
        TaskPriorityEnum priority,
        Guid creatorId,
        DateTime? dueDate) : base(id)
    {
        OrganizationId = organizationId;
        TeamId = teamId;
        Title = title;
        Description = description;
        Status = TaskStatusEnum.ToDo;
        Priority = priority;
        CreatorId = creatorId;
        AssigneeId = creatorId; // Creator is initially assigned
        DueDate = dueDate;
    }

    public static Result<Task> Create(
        Guid organizationId,
        Guid? teamId,
        string title,
        string? description,
        TaskPriorityEnum priority,
        Guid creatorId,
        DateTime? dueDate)
    {
        var titleResult = TaskTitle.Create(title);
        if (titleResult.IsFailure)
            return Result<Task>.Failure(titleResult.Error);

        if (dueDate.HasValue && dueDate.Value < DateTime.UtcNow)
            return Result<Task>.Failure(
                Error.Validation("Task.DueDate.Past", "Due date cannot be in the past"));

        var id = TaskId.New();
        var task = new Task(id, organizationId, teamId, titleResult.Value, description, priority, creatorId, dueDate);

        task.RaiseDomainEvent(new TaskCreatedDomainEvent(
            id.Value,
            organizationId,
            teamId,
            titleResult.Value.Value,
            creatorId));

        return Result<Task>.Success(task);
    }

    public Result Update(string title, string? description, TaskPriorityEnum priority, DateTime? dueDate)
    {
        if (Status == TaskStatusEnum.Cancelled)
            return Result.Failure(
                Error.Validation("Task.Cancelled", "Cannot update cancelled task"));

        var titleResult = TaskTitle.Create(title);
        if (titleResult.IsFailure)
            return Result.Failure(titleResult.Error);

        if (dueDate.HasValue && dueDate.Value < DateTime.UtcNow && Status != TaskStatusEnum.Done)
            return Result.Failure(
                Error.Validation("Task.DueDate.Past", "Due date cannot be in the past for incomplete tasks"));

        Title = titleResult.Value;
        Description = description;
        Priority = priority;
        DueDate = dueDate;

        RaiseDomainEvent(new TaskUpdatedDomainEvent(Id.Value, title));

        return Result.Success();
    }

    public Result Assign(Guid assigneeId, Guid requestingUserId)
    {
        if (Status == TaskStatusEnum.Cancelled)
            return Result.Failure(
                Error.Validation("Task.Cancelled", "Cannot assign cancelled task"));

        if (Status == TaskStatusEnum.Done)
            return Result.Failure(
                Error.Validation("Task.Completed", "Cannot reassign completed task"));

        AssigneeId = assigneeId;

        RaiseDomainEvent(new TaskAssignedDomainEvent(Id.Value, assigneeId, requestingUserId));

        return Result.Success();
    }

    public Result ChangeStatus(TaskStatusEnum newStatus, Guid requestingUserId)
    {
        if (Status == TaskStatusEnum.Cancelled)
            return Result.Failure(
                Error.Validation("Task.Cancelled", "Cannot change status of cancelled task"));

        if (Status == newStatus)
            return Result.Success(); // No change needed

        var oldStatus = Status;
        Status = newStatus;

        if (newStatus == TaskStatusEnum.Done && !CompletedAt.HasValue)
        {
            CompletedAt = DateTime.UtcNow;
        }
        else if (newStatus != TaskStatusEnum.Done && CompletedAt.HasValue)
        {
            CompletedAt = null; // Reopened
        }

        RaiseDomainEvent(new TaskStatusChangedDomainEvent(Id.Value, oldStatus, newStatus, requestingUserId));

        return Result.Success();
    }

    public Result Complete(Guid requestingUserId)
    {
        if (Status == TaskStatusEnum.Cancelled)
            return Result.Failure(
                Error.Validation("Task.Cancelled", "Cannot complete cancelled task"));

        if (Status == TaskStatusEnum.Done)
            return Result.Success(); // Already completed

        Status = TaskStatusEnum.Done;
        CompletedAt = DateTime.UtcNow;

        RaiseDomainEvent(new TaskCompletedDomainEvent(Id.Value, requestingUserId, CompletedAt.Value));

        return Result.Success();
    }

    public Result AddComment(Guid userId, string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return Result.Failure(
                Error.Validation("Task.Comment.Empty", "Comment content is required"));

        if (content.Length > 2000)
            return Result.Failure(
                Error.Validation("Task.Comment.TooLong", "Comment cannot exceed 2000 characters"));

        var commentId = Guid.NewGuid();
        var comment = new TaskComment(commentId, Id.Value, userId, content.Trim(), DateTime.UtcNow);
        _comments.Add(comment);

        RaiseDomainEvent(new TaskCommentAddedDomainEvent(Id.Value, userId, content));

        return Result.Success();
    }

    public Result Cancel(Guid requestingUserId)
    {
        if (Status == TaskStatusEnum.Cancelled)
            return Result.Success(); // Already cancelled

        if (Status == TaskStatusEnum.Done)
            return Result.Failure(
                Error.Validation("Task.AlreadyCompleted", "Cannot cancel completed task"));

        Status = TaskStatusEnum.Cancelled;

        RaiseDomainEvent(new TaskCancelledDomainEvent(Id.Value, requestingUserId));

        return Result.Success();
    }

    public Result UpdateComment(Guid commentId, Guid requestingUserId, string newContent)
    {
        if (string.IsNullOrWhiteSpace(newContent))
            return Result.Failure(
                Error.Validation("Task.Comment.Empty", "Comment content is required"));

        if (newContent.Length > 2000)
            return Result.Failure(
                Error.Validation("Task.Comment.TooLong", "Comment cannot exceed 2000 characters"));

        var comment = _comments.FirstOrDefault(c => c.Id == commentId && c.DeletedAt == null);
        if (comment is null)
            return Result.Failure(
                Error.NotFound("Task.Comment.NotFound", "Comment not found"));

        if (comment.UserId != requestingUserId)
            return Result.Failure(
                Error.Validation("Task.Comment.Unauthorized", "Only the comment author can edit it"));

        var createdTime = comment.CreatedAt;
        if (DateTime.UtcNow.Subtract(createdTime).TotalHours > 24)
            return Result.Failure(
                Error.Validation("Task.Comment.EditExpired", "Comments can only be edited within 24 hours"));

        comment.Edit(newContent.Trim());

        RaiseDomainEvent(new TaskCommentUpdatedDomainEvent(Id.Value, commentId, requestingUserId, newContent.Trim()));

        return Result.Success();
    }

    public Result DeleteComment(Guid commentId, Guid requestingUserId)
    {
        var comment = _comments.FirstOrDefault(c => c.Id == commentId && c.DeletedAt == null);
        if (comment is null)
            return Result.Failure(
                Error.NotFound("Task.Comment.NotFound", "Comment not found"));

        if (comment.UserId != requestingUserId && CreatorId != requestingUserId)
            return Result.Failure(
                Error.Validation("Task.Comment.Unauthorized", "Only the comment author or task creator can delete it"));

        comment.Delete();

        RaiseDomainEvent(new TaskCommentDeletedDomainEvent(Id.Value, commentId, requestingUserId));

        return Result.Success();
    }

    public Result AddChecklistItem(string description)
    {
        if (Status == TaskStatusEnum.Cancelled)
            return Result.Failure(
                Error.Validation("Task.Cancelled", "Cannot add checklist items to cancelled task"));

        if (Status == TaskStatusEnum.Done)
            return Result.Failure(
                Error.Validation("Task.Completed", "Cannot add checklist items to completed task"));

        if (string.IsNullOrWhiteSpace(description))
            return Result.Failure(
                Error.Validation("Task.ChecklistItem.Empty", "Checklist item description is required"));

        if (description.Length > 500)
            return Result.Failure(
                Error.Validation("Task.ChecklistItem.TooLong", "Checklist item cannot exceed 500 characters"));

        if (_checklistItems.Count >= 50)
            return Result.Failure(
                Error.Validation("Task.ChecklistItem.MaxReached", "Maximum 50 checklist items per task"));

        var itemId = Guid.NewGuid();
        var order = _checklistItems.Count + 1;
        var item = new ChecklistItem(itemId, Id.Value, description.Trim(), order, DateTime.UtcNow);
        _checklistItems.Add(item);

        RaiseDomainEvent(new ChecklistItemAddedDomainEvent(Id.Value, itemId, description.Trim()));

        return Result.Success();
    }

    public Result ToggleChecklistItem(Guid itemId, Guid userId)
    {
        var item = _checklistItems.FirstOrDefault(c => c.Id == itemId);
        if (item is null)
            return Result.Failure(
                Error.NotFound("Task.ChecklistItem.NotFound", "Checklist item not found"));

        item.Toggle(userId);

        RaiseDomainEvent(new ChecklistItemToggledDomainEvent(Id.Value, itemId, item.IsCompleted, userId));

        return Result.Success();
    }

    public Result DeleteChecklistItem(Guid itemId)
    {
        var item = _checklistItems.FirstOrDefault(c => c.Id == itemId);
        if (item is null)
            return Result.Failure(
                Error.NotFound("Task.ChecklistItem.NotFound", "Checklist item not found"));

        _checklistItems.Remove(item);

        RaiseDomainEvent(new ChecklistItemDeletedDomainEvent(Id.Value, itemId));

        return Result.Success();
    }

    public Result SetReminder(DateTime reminderAt)
    {
        if (reminderAt <= DateTime.UtcNow)
            return Result.Failure(
                Error.Validation("Task.Reminder.Past", "Reminder time must be in the future"));

        if (DueDate.HasValue && reminderAt > DueDate.Value)
            return Result.Failure(
                Error.Validation("Task.Reminder.AfterDueDate", "Reminder must be before due date"));

        ReminderAt = reminderAt;

        RaiseDomainEvent(new ReminderSetDomainEvent(Id.Value, reminderAt));

        return Result.Success();
    }

    public Result RemoveReminder()
        {
            ReminderAt = null;

            RaiseDomainEvent(new ReminderRemovedDomainEvent(Id.Value));

            return Result.Success();
        }

        public Result Unassign()
        {
            if (Status == TaskStatusEnum.Cancelled || Status == TaskStatusEnum.Done)
                return Result.Failure(
                    Error.Validation("Task.CannotUnassign", "Cannot unassign completed or cancelled task"));

            if (AssigneeId is null)
                return Result.Success(); // Already unassigned

            var previousAssignee = AssigneeId;
            AssigneeId = null;

            RaiseDomainEvent(new TaskUnassignedDomainEvent(Id.Value, previousAssignee.Value));

            return Result.Success();
        }

        public Result AddAttachment(Guid fileId)
        {
            if (Status == TaskStatusEnum.Cancelled)
                return Result.Failure(
                    Error.Validation("Task.Cancelled", "Cannot add attachments to cancelled task"));

            RaiseDomainEvent(new TaskAttachmentAddedDomainEvent(Id.Value, fileId));

            return Result.Success();
        }
    }
