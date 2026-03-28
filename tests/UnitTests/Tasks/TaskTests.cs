using FluentAssertions;
using SharedTaskPriority = SharedKernel.Domain.Enums.TaskPriority;
using SharedTaskStatus = SharedKernel.Domain.Enums.TaskStatus;
using System.Reflection;
using TaskAggregate = Tasks.Domain.Aggregates.Task;

namespace UnitTests.Tasks;

public class TaskTests
{
    [Fact(DisplayName = "TASKS-P0-01 Create task should reject past due date")]
    public void Create_ShouldFail_WhenDueDateIsInThePast()
    {
        var result = TaskAggregate.Create(
            organizationId: Guid.NewGuid(),
            teamId: Guid.NewGuid(),
            title: "Implement MVP task",
            description: "desc",
            priority: SharedTaskPriority.High,
            creatorId: Guid.NewGuid(),
            dueDate: DateTime.UtcNow.AddMinutes(-1),
            utcNow: DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Task.DueDate.Past");
    }

    [Fact(DisplayName = "TASKS-P0-02 Create task should set initial status and assignee")]
    public void Create_ShouldInitializeStatusAndAssignee_WhenInputIsValid()
    {
        var creatorId = Guid.NewGuid();

        var result = TaskAggregate.Create(
            organizationId: Guid.NewGuid(),
            teamId: Guid.NewGuid(),
            title: "Implement MVP task",
            description: "desc",
            priority: SharedTaskPriority.Medium,
            creatorId: creatorId,
            dueDate: DateTime.UtcNow.AddDays(2),
            utcNow: DateTime.UtcNow);

        result.IsSuccess.Should().BeTrue();
        result.Value.Status.Should().Be(SharedTaskStatus.ToDo);
        result.Value.AssigneeId.Should().Be(creatorId);
    }

    [Fact(DisplayName = "TASKS-P0-04 Change status should update status and completion time when done")]
    public void ChangeStatus_ShouldSetCompletedAt_WhenChangedToDone()
    {
        var task = CreateValidTask();
        task.ChangeStatus(SharedTaskStatus.InProgress, Guid.NewGuid(), DateTime.UtcNow);
        task.ChangeStatus(SharedTaskStatus.InReview, Guid.NewGuid(), DateTime.UtcNow);

        var result = task.ChangeStatus(SharedTaskStatus.Done, Guid.NewGuid(), DateTime.UtcNow);

        result.IsSuccess.Should().BeTrue();
        task.Status.Should().Be(SharedTaskStatus.Done);
        task.CompletedAt.Should().NotBeNull();
    }

    [Fact(DisplayName = "TASKS-P0-04 Invalid task status transition should be rejected")]
    public void ChangeStatus_ShouldFail_WhenTransitionIsInvalid()
    {
        var task = CreateValidTask();

        var result = task.ChangeStatus(SharedTaskStatus.Done, Guid.NewGuid(), DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Task.InvalidStatusTransition");
    }

    [Fact(DisplayName = "TASKS-P0-05 Cancelled task should block status changes")]
    public void ChangeStatus_ShouldFail_WhenTaskCancelled()
    {
        var task = CreateValidTask();
        task.Cancel(Guid.NewGuid());

        var result = task.ChangeStatus(SharedTaskStatus.InProgress, Guid.NewGuid(), DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Task.Cancelled");
    }

    [Fact(DisplayName = "TASKS-P0-05 Cancelled task should block updates")]
    public void Update_ShouldFail_WhenTaskCancelled()
    {
        var task = CreateValidTask();
        task.Cancel(Guid.NewGuid());

        var result = task.Update("Updated title", "updated", SharedTaskPriority.Urgent, DateTime.UtcNow.AddDays(2), DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Task.Cancelled");
    }

    [Fact(DisplayName = "TASKS-P0-05 Cancel command should be idempotent")]
    public void Cancel_ShouldBeIdempotent_WhenTaskAlreadyCancelled()
    {
        var task = CreateValidTask();
        task.Cancel(Guid.NewGuid()).IsSuccess.Should().BeTrue();

        var result = task.Cancel(Guid.NewGuid());

        result.IsSuccess.Should().BeTrue();
        task.Status.Should().Be(SharedTaskStatus.Cancelled);
    }

    [Fact(DisplayName = "TASKS-P0-06 Complete task should set completed timestamp")]
    public void Complete_ShouldSetCompletedAt_WhenTaskIsNotCancelled()
    {
        var task = CreateValidTask();

        var result = task.Complete(Guid.NewGuid(), DateTime.UtcNow);

        result.IsSuccess.Should().BeTrue();
        task.Status.Should().Be(SharedTaskStatus.Done);
        task.CompletedAt.Should().NotBeNull();
    }

    [Fact(DisplayName = "TASKS-P0-06 Complete command should be idempotent")]
    public void Complete_ShouldBeIdempotent_WhenTaskAlreadyCompleted()
    {
        var task = CreateValidTask();
        task.Complete(Guid.NewGuid(), DateTime.UtcNow).IsSuccess.Should().BeTrue();

        var result = task.Complete(Guid.NewGuid(), DateTime.UtcNow);

        result.IsSuccess.Should().BeTrue();
        task.Status.Should().Be(SharedTaskStatus.Done);
    }

    [Fact(DisplayName = "TASKS-P0-07 Cancel completed task should fail")]
    public void Cancel_ShouldFail_WhenTaskAlreadyCompleted()
    {
        var task = CreateValidTask();
        task.Complete(Guid.NewGuid(), DateTime.UtcNow);

        var result = task.Cancel(Guid.NewGuid());

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Task.AlreadyCompleted");
    }

    [Fact(DisplayName = "TASKS-P0-08 Reminder should not be after due date")]
    public void SetReminder_ShouldFail_WhenReminderIsAfterDueDate()
    {
        var task = CreateValidTask(DateTime.UtcNow.AddDays(1));

        var result = task.SetReminder(DateTime.UtcNow.AddDays(2), Guid.NewGuid(), DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Task.Reminder.AfterDueDate");
    }

    [Fact(DisplayName = "TASKS-P0-09 Checklist enforces maximum 50 items")]
    public void AddChecklistItem_ShouldFail_WhenItemCountExceeds50()
    {
        var task = CreateValidTask();
        for (var i = 0; i < 50; i++)
        {
            task.AddChecklistItem($"item {i}", Guid.NewGuid(), DateTime.UtcNow).IsSuccess.Should().BeTrue();
        }

        var result = task.AddChecklistItem("item 51", Guid.NewGuid(), DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Task.Checklist.MaxItems");
    }

    [Fact(DisplayName = "TASKS-P0-10 Only comment author can edit comment")]
    public void UpdateComment_ShouldFail_WhenRequesterIsNotAuthor()
    {
        var task = CreateValidTask();
        var authorId = Guid.NewGuid();
        task.AddComment(authorId, "Initial comment", DateTime.UtcNow);
        var commentId = task.Comments.Single().Id;

        var result = task.UpdateComment(commentId, Guid.NewGuid(), "Edited", DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Task.Comment.Unauthorized");
    }

    [Fact(DisplayName = "TASKS-P0-10 Comment edit should fail after 24 hours")]
    public void UpdateComment_ShouldFail_WhenEditWindowExpired()
    {
        var task = CreateValidTask();
        var authorId = Guid.NewGuid();
        task.AddComment(authorId, "Initial comment", DateTime.UtcNow);
        var comment = task.Comments.Single();
        SetCommentCreatedAt(comment, DateTime.UtcNow.AddHours(-25));

        var result = task.UpdateComment(comment.Id, authorId, "Edited", DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Task.Comment.EditExpired");
    }

    private static TaskAggregate CreateValidTask(DateTime? dueDate = null)
    {
        return TaskAggregate.Create(
            organizationId: Guid.NewGuid(),
            teamId: Guid.NewGuid(),
            title: "Implement MVP task",
            description: "desc",
            priority: SharedTaskPriority.High,
            creatorId: Guid.NewGuid(),
            dueDate: dueDate ?? DateTime.UtcNow.AddDays(3),
            utcNow: DateTime.UtcNow).Value;
    }

    private static void SetCommentCreatedAt(object comment, DateTime value)
    {
        var property = comment.GetType().GetProperty("CreatedAt", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        property.Should().NotBeNull();
        property!.SetValue(comment, value);
    }
}
