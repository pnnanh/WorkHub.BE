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

    public Guid OrganizationId { get; private set; }
    public Guid? TeamId { get; private set; }
    public TaskTitle Title { get; private set; } = null!;
    public string? Description { get; private set; }
    public TaskStatusEnum Status { get; private set; }
    public TaskPriorityEnum Priority { get; private set; }
    public Guid CreatorId { get; private set; }
    public Guid? AssigneeId { get; private set; }
    public DateTime? DueDate { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public IReadOnlyCollection<TaskComment> Comments => _comments.AsReadOnly();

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
}
