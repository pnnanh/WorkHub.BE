using BuildingBlocks.Domain;
using BuildingBlocks.IntegrationEvents;
using BuildingBlocks.Persistence;
using BuildingBlocks.Results;
using BuildingBlocks.Validation;
using Tasks.Domain.Entities;
using Tasks.Domain.Events;
using Tasks.Domain.ValueObjects;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;

namespace Tasks.Domain.Aggregates;

public sealed class Task : AggregateRoot<TaskId>, IOrganizationScoped, ISoftDeletable
{
    private readonly List<TaskComment> _comments = new();
    private readonly List<ChecklistItem> _checklistItems = new();
    private readonly List<TaskLabel> _labels = new();
    private readonly List<TaskDependency> _blockers = new();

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
    /// <summary>
    /// True once the task has been flagged overdue by the scheduled detection job.
    /// Prevents repeated overdue events for the same task.
    /// </summary>
    public bool IsOverdue { get; private set; }
    public IReadOnlyCollection<TaskComment> Comments => _comments.AsReadOnly();
    public IReadOnlyCollection<ChecklistItem> ChecklistItems => _checklistItems.AsReadOnly();
    public IReadOnlyCollection<TaskLabel> Labels => _labels.AsReadOnly();
    /// <summary>Tasks that must be completed before this task can proceed.</summary>
    public IReadOnlyCollection<TaskDependency> Blockers => _blockers.AsReadOnly();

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
        DateTime? dueDate,
        DateTime utcNow)
    {
        var titleResult = TaskTitle.Create(title);
        if (titleResult.IsFailure)
            return Result<Task>.Failure(titleResult.Error);

        if (dueDate.HasValue && dueDate.Value < utcNow)
            return Result<Task>.Failure(
                Error.Validation(ErrorCodes.TaskDueDatePast, "Due date cannot be in the past"));

        var sanitizedDescription = description is not null ? TextSanitizer.SanitizePlainText(description) : null;

        var id = TaskId.New();
        var task = new Task(id, organizationId, teamId, titleResult.Value, sanitizedDescription, priority, creatorId, dueDate);

        task.RaiseDomainEvent(new TaskCreatedDomainEvent(
            id.Value,
            organizationId,
            teamId,
            titleResult.Value.Value,
            creatorId));

        task.RaiseDomainEvent(new TaskCreatedIntegrationEvent(
            id.Value,
            organizationId,
            teamId,
            titleResult.Value.Value,
            creatorId));

        return Result<Task>.Success(task);
    }

    public Result Update(string title, string? description, TaskPriorityEnum priority, DateTime? dueDate, DateTime utcNow)
    {
        if (Status == TaskStatusEnum.Cancelled)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskCancelled, "Cannot update cancelled task"));

        var titleResult = TaskTitle.Create(title);
        if (titleResult.IsFailure)
            return Result.Failure(titleResult.Error);

        if (dueDate.HasValue && dueDate.Value < utcNow && Status != TaskStatusEnum.Done)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskDueDatePast, "Due date cannot be in the past for incomplete tasks"));

        Title = titleResult.Value;
        Description = description is not null ? TextSanitizer.SanitizePlainText(description) : null;
        Priority = priority;
        DueDate = dueDate;

        RaiseDomainEvent(new TaskUpdatedDomainEvent(Id.Value, title));

        return Result.Success();
    }

    public Result Assign(Guid assigneeId, Guid requestingUserId)
    {
        if (Status == TaskStatusEnum.Cancelled)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskCancelled, "Cannot assign cancelled task"));

        if (Status == TaskStatusEnum.Done)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskCompleted, "Cannot reassign completed task"));

        AssigneeId = assigneeId;

        RaiseDomainEvent(new TaskAssignedDomainEvent(Id.Value, assigneeId, requestingUserId));
        RaiseDomainEvent(new TaskAssignedIntegrationEvent(Id.Value, assigneeId, requestingUserId));

        return Result.Success();
    }

    public Result ChangeStatus(TaskStatusEnum newStatus, Guid requestingUserId, DateTime utcNow)
    {
        if (Status == TaskStatusEnum.Cancelled)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskCancelled, "Cannot change status of cancelled task"));

        if (Status == newStatus)
            return Result.Success(); // No change needed

        if (!IsValidStatusTransition(Status, newStatus))
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskInvalidStatusTransition, $"Invalid status transition from {Status} to {newStatus}"));

        var oldStatus = Status;
        Status = newStatus;

        if (newStatus == TaskStatusEnum.Done && !CompletedAt.HasValue)
        {
            CompletedAt = utcNow;
        }
        else if (newStatus != TaskStatusEnum.Done && CompletedAt.HasValue)
        {
            CompletedAt = null; // Reopened
        }

        RaiseDomainEvent(new TaskStatusChangedDomainEvent(Id.Value, oldStatus, newStatus, requestingUserId));

        return Result.Success();
    }

    public Result Complete(Guid requestingUserId, DateTime utcNow)
    {
        if (Status == TaskStatusEnum.Cancelled)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskCancelled, "Cannot complete cancelled task"));

        if (Status == TaskStatusEnum.Done)
            return Result.Success(); // Already completed

        Status = TaskStatusEnum.Done;
        CompletedAt = utcNow;

        RaiseDomainEvent(new TaskCompletedDomainEvent(Id.Value, requestingUserId, CompletedAt.Value));
        RaiseDomainEvent(new TaskCompletedIntegrationEvent(Id.Value, requestingUserId, CompletedAt.Value));

        return Result.Success();
    }

    public Result AddComment(Guid userId, string content, DateTime utcNow, IReadOnlyList<Guid>? mentionedUserIds = null)
    {
        if (string.IsNullOrWhiteSpace(content))
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskCommentEmpty, "Comment content is required"));

        content = TextSanitizer.SanitizePlainText(content);

        if (content.Length > 2000)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskCommentTooLong, "Comment cannot exceed 2000 characters"));

        var commentId = Guid.NewGuid();
        var comment = new TaskComment(commentId, Id.Value, userId, content.Trim(), utcNow);
        _comments.Add(comment);

        RaiseDomainEvent(new TaskCommentAddedDomainEvent(
            Id.Value,
            userId,
            content,
            mentionedUserIds ?? []));

        return Result.Success();
    }

    public Result Cancel(Guid requestingUserId)
    {
        if (Status == TaskStatusEnum.Cancelled)
            return Result.Success(); // Already cancelled

        if (Status == TaskStatusEnum.Done)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskAlreadyCompleted, "Cannot cancel completed task"));

        Status = TaskStatusEnum.Cancelled;

        RaiseDomainEvent(new TaskCancelledDomainEvent(Id.Value, requestingUserId));

        return Result.Success();
    }

    public Result CancelForSystem()
    {
        if (Status == TaskStatusEnum.Cancelled)
            return Result.Success();

        if (Status == TaskStatusEnum.Done)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskAlreadyCompleted, "Cannot cancel completed task"));

        Status = TaskStatusEnum.Cancelled;

        RaiseDomainEvent(new TaskCancelledDomainEvent(Id.Value, Guid.Empty));

        return Result.Success();
    }

    public Result UpdateComment(Guid commentId, Guid requestingUserId, string newContent, DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(newContent))
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskCommentEmpty, "Comment content is required"));

        newContent = TextSanitizer.SanitizePlainText(newContent);

        if (newContent.Length > 2000)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskCommentTooLong, "Comment cannot exceed 2000 characters"));

        var comment = _comments.FirstOrDefault(c => c.Id == commentId && c.DeletedAt == null);
        if (comment is null)
            return Result.Failure(
                Error.NotFound(ErrorCodes.TaskCommentNotFound, "Comment not found"));

        if (comment.UserId != requestingUserId)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskCommentUnauthorized, "Only the comment author can edit it"));

        var createdTime = comment.CreatedAt;
        if (utcNow.Subtract(createdTime).TotalHours > 24)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskCommentEditExpired, "Comments can only be edited within 24 hours"));

        comment.Edit(newContent.Trim(), utcNow);

        RaiseDomainEvent(new TaskCommentUpdatedDomainEvent(Id.Value, commentId, requestingUserId, newContent.Trim()));

        return Result.Success();
    }

    public Result DeleteComment(Guid commentId, Guid requestingUserId, DateTime utcNow)
    {
        var comment = _comments.FirstOrDefault(c => c.Id == commentId && c.DeletedAt == null);
        if (comment is null)
            return Result.Failure(
                Error.NotFound(ErrorCodes.TaskCommentNotFound, "Comment not found"));

        if (comment.UserId != requestingUserId && CreatorId != requestingUserId)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskCommentUnauthorized, "Only the comment author or task creator can delete it"));

        comment.Delete(utcNow);

        RaiseDomainEvent(new TaskCommentDeletedDomainEvent(Id.Value, commentId, requestingUserId));

        return Result.Success();
    }

    public Result AddChecklistItem(string description, Guid requestingUserId, DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(description))
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskChecklistEmpty, "Checklist item description is required"));

        if (description.Length > 500)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskChecklistTooLong, "Checklist item description cannot exceed 500 characters"));

        if (Status == TaskStatusEnum.Cancelled)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskCancelled, "Cannot add checklist items to cancelled task"));

        if (_checklistItems.Count >= 50)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskChecklistMaxItems, "Checklist cannot exceed 50 items"));

        var itemId = Guid.NewGuid();
        var order = _checklistItems.Count + 1;
        var item = new ChecklistItem(itemId, Id.Value, description.Trim(), order, utcNow);
        _checklistItems.Add(item);

        RaiseDomainEvent(new TaskChecklistItemAddedDomainEvent(Id.Value, itemId, description.Trim(), requestingUserId));

        return Result.Success();
    }

    public Result ToggleChecklistItem(Guid itemId, Guid requestingUserId, DateTime utcNow)
    {
        var item = _checklistItems.FirstOrDefault(i => i.Id == itemId);
        if (item is null)
            return Result.Failure(
                Error.NotFound(ErrorCodes.TaskChecklistNotFound, "Checklist item not found"));

        if (Status == TaskStatusEnum.Cancelled)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskCancelled, "Cannot modify checklist of cancelled task"));

        item.Toggle(requestingUserId, utcNow);

        RaiseDomainEvent(new TaskChecklistItemToggledDomainEvent(Id.Value, itemId, item.IsCompleted, requestingUserId));

        return Result.Success();
    }

    public Result DeleteChecklistItem(Guid itemId, Guid requestingUserId)
    {
        var item = _checklistItems.FirstOrDefault(i => i.Id == itemId);
        if (item is null)
            return Result.Failure(
                Error.NotFound(ErrorCodes.TaskChecklistNotFound, "Checklist item not found"));

        if (Status == TaskStatusEnum.Cancelled)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskCancelled, "Cannot modify checklist of cancelled task"));

        _checklistItems.Remove(item);

        RaiseDomainEvent(new TaskChecklistItemDeletedDomainEvent(Id.Value, itemId, requestingUserId));

        return Result.Success();
    }

    public Result ReorderChecklistItems(List<Guid> orderedItemIds)
    {
        if (Status == TaskStatusEnum.Cancelled)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskCancelled, "Cannot modify checklist of cancelled task"));

        if (orderedItemIds.Count != _checklistItems.Count)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskChecklistReorderInvalid, "Must provide all checklist item IDs"));

        for (var i = 0; i < orderedItemIds.Count; i++)
        {
            var item = _checklistItems.FirstOrDefault(ci => ci.Id == orderedItemIds[i]);
            if (item is null)
                return Result.Failure(
                    Error.Validation(ErrorCodes.TaskChecklistReorderInvalid, $"Checklist item {orderedItemIds[i]} not found"));

            item.SetOrder(i + 1);
        }

        return Result.Success();
    }

    public Result SetReminder(DateTime reminderTime, Guid requestingUserId, DateTime utcNow)
    {
        if (reminderTime <= utcNow)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskReminderPast, "Reminder time must be in the future"));

        if (Status == TaskStatusEnum.Cancelled || Status == TaskStatusEnum.Done)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskInvalidStatus, "Cannot set reminder for cancelled or completed tasks"));

        if (DueDate.HasValue && reminderTime > DueDate.Value)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskReminderAfterDueDate, "Reminder time cannot be after due date"));

        ReminderAt = reminderTime;

        RaiseDomainEvent(new TaskReminderSetDomainEvent(Id.Value, reminderTime, requestingUserId));

        return Result.Success();
    }

    public Result RemoveReminder(Guid requestingUserId)
    {
        if (!ReminderAt.HasValue)
            return Result.Success(); // No reminder to remove

        ReminderAt = null;

        RaiseDomainEvent(new TaskReminderRemovedDomainEvent(Id.Value, requestingUserId));

        return Result.Success();
    }

    public Result Unassign()
    {
        if (Status == TaskStatusEnum.Cancelled || Status == TaskStatusEnum.Done)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskCannotUnassign, "Cannot unassign completed or cancelled task"));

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
                Error.Validation(ErrorCodes.TaskCancelled, "Cannot add attachments to cancelled task"));

        RaiseDomainEvent(new TaskAttachmentAddedDomainEvent(Id.Value, fileId));

        return Result.Success();
    }

    public Result AddLabel(string name, string? color, DateTime utcNow)
    {
        if (Status == TaskStatusEnum.Cancelled)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskCancelled, "Cannot add labels to cancelled task"));

        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskLabelNameEmpty, "Label name is required"));

        if (name.Length > 50)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskLabelNameTooLong, "Label name cannot exceed 50 characters"));

        if (_labels.Any(l => l.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskLabelAlreadyExists, "Label already exists on this task"));

        if (_labels.Count >= 20)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskLabelMaxItems, "Task cannot have more than 20 labels"));

        var labelId = Guid.NewGuid();
        var label = new TaskLabel(labelId, Id.Value, name.Trim(), color, utcNow);
        _labels.Add(label);

        RaiseDomainEvent(new TaskLabelAddedDomainEvent(Id.Value, labelId, name.Trim()));

        return Result.Success();
    }

    public Result RemoveLabel(Guid labelId)
    {
        var label = _labels.FirstOrDefault(l => l.Id == labelId);
        if (label is null)
            return Result.Failure(
                Error.NotFound(ErrorCodes.TaskLabelNotFound, "Label not found"));

        _labels.Remove(label);

        RaiseDomainEvent(new TaskLabelRemovedDomainEvent(Id.Value, labelId));

        return Result.Success();
    }

    private static bool IsValidStatusTransition(TaskStatusEnum current, TaskStatusEnum next)
    {
        return current switch
        {
            TaskStatusEnum.ToDo => next is TaskStatusEnum.InProgress or TaskStatusEnum.Cancelled,
            TaskStatusEnum.InProgress => next is TaskStatusEnum.InReview or TaskStatusEnum.ToDo or TaskStatusEnum.Cancelled,
            TaskStatusEnum.InReview => next is TaskStatusEnum.Done or TaskStatusEnum.InProgress or TaskStatusEnum.Cancelled,
            TaskStatusEnum.Done => next is TaskStatusEnum.ToDo,
            TaskStatusEnum.Cancelled => false,
            _ => false
        };
    }

    public Result Reopen(Guid requestingUserId, DateTime utcNow)
    {
        if (Status != TaskStatusEnum.Done)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskInvalidStatusTransition, "Only completed tasks can be reopened"));

        var oldStatus = Status;
        Status = TaskStatusEnum.ToDo;
        CompletedAt = null;

        RaiseDomainEvent(new TaskStatusChangedDomainEvent(Id.Value, oldStatus, Status, requestingUserId));

        return Result.Success();
    }

    /// <summary>
    /// Soft-delete this task. Raises <see cref="TaskDeletedDomainEvent"/> for cascade handlers.
    /// </summary>
    public Result SoftDelete(Guid requestingUserId, DateTime utcNow)
    {
        if (IsDeleted)
            return Result.Success(); // Already deleted — idempotent

        Delete(utcNow); // Base Entity.Delete() sets IsDeleted + DeletedAt

        RaiseDomainEvent(new TaskDeletedDomainEvent(Id.Value, requestingUserId));

        return Result.Success();
    }

    /// <summary>
    /// Add a blocker dependency. The caller must supply the complete set of transitive dependencies    /// (<paramref name="allDependencies"/>) to detect cycles before persisting.
    /// </summary>
    /// <param name="blockerTaskId">The task that must be completed first.</param>
    /// <param name="allDependencies">
    /// All existing <see cref="TaskDependency"/> rows in the same organization,
    /// used for DAG cycle detection.
    /// </param>
    public Result AddBlocker(Guid blockerTaskId, IReadOnlyList<TaskDependency> allDependencies)
    {
        if (blockerTaskId == Id.Value)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskDependencySelf, "A task cannot block itself"));

        if (_blockers.Any(b => b.BlockerTaskId == blockerTaskId))
            return Result.Success(); // Already linked — idempotent

        // DAG cycle detection: would the new edge create a cycle?
        if (WouldCreateCycle(Id.Value, blockerTaskId, allDependencies))
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskDependencyCycle, "Adding this blocker would create a dependency cycle"));

        _blockers.Add(new TaskDependency(Id.Value, blockerTaskId));

        RaiseDomainEvent(new TaskBlockerAddedDomainEvent(Id.Value, blockerTaskId));

        return Result.Success();
    }

    /// <summary>
    /// Remove an existing blocker dependency.
    /// </summary>
    public Result RemoveBlocker(Guid blockerTaskId)
    {
        var dependency = _blockers.FirstOrDefault(b => b.BlockerTaskId == blockerTaskId);
        if (dependency is null)
            return Result.Failure(
                Error.NotFound(ErrorCodes.TaskDependencyNotFound, "Blocker dependency not found"));

        _blockers.Remove(dependency);

        RaiseDomainEvent(new TaskBlockerRemovedDomainEvent(Id.Value, blockerTaskId));

        return Result.Success();
    }

    /// <summary>
    /// Returns true if adding an edge (blockedTask → blockerTask) would create a cycle.
    /// Uses DFS on the existing dependency graph.
    /// </summary>
    private static bool WouldCreateCycle(
        Guid blockedTaskId,
        Guid blockerTaskId,
        IReadOnlyList<TaskDependency> allDependencies)
    {
        // Build adjacency: task → tasks it blocks (i.e. "blockedTaskId is blocked by blockerTaskId"
        // means blockerTaskId must finish before blockedTaskId → edge: blocker → blocked in reachability terms)
        // We need to check: can we reach blockedTaskId starting from blockerTaskId in the existing graph?
        // If yes, adding the new edge creates a cycle.
        var visited = new HashSet<Guid>();
        var queue = new Queue<Guid>();
        queue.Enqueue(blockerTaskId);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (current == blockedTaskId)
                return true; // Cycle detected

            if (!visited.Add(current))
                continue;

            // All tasks that `current` blocks (current must finish before these)
            foreach (var dep in allDependencies.Where(d => d.BlockerTaskId == current))
                queue.Enqueue(dep.BlockedTaskId);
        }

        return false;
    }

    /// <summary>
    /// Flag this task as overdue. Idempotent — does nothing when already flagged.    /// Raises <see cref="TaskOverdueDomainEvent"/> once so downstream handlers can
    /// notify assignees and update dashboards.
    /// </summary>
    public Result MarkAsOverdue()
    {
        if (IsOverdue)
            return Result.Success(); // Already flagged — idempotent

        if (Status is TaskStatusEnum.Done or TaskStatusEnum.Cancelled)
            return Result.Failure(
                Error.Validation(ErrorCodes.TaskInvalidStatus, "Cannot mark a completed or cancelled task as overdue"));

        IsOverdue = true;

        RaiseDomainEvent(new TaskOverdueDomainEvent(Id.Value, OrganizationId, AssigneeId, DueDate!.Value));

        return Result.Success();
    }
}
