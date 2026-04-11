using FluentAssertions;
using NSubstitute;
using SharedKernel.Application;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;
using Tasks.Application;
using Tasks.Application.Commands.AddLabel;
using Tasks.Application.Commands.BulkAssignTask;
using Tasks.Application.Commands.BulkCancelTasks;
using Tasks.Application.Commands.BulkUpdateTaskStatus;
using Tasks.Application.Commands.RemoveLabel;
using Tasks.Application.Commands.ReorderChecklistItems;
using Tasks.Domain.Repositories;
using TaskAggregate = Tasks.Domain.Aggregates.Task;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;

namespace UnitTests.Tasks;

public class TaskCommandHandlersTests
{
    [Fact(DisplayName = "TASKS-P1-CMD-01 BulkUpdateTaskStatus should fail when user is not authenticated")]
    public async Task BulkUpdateTaskStatus_ShouldFail_WhenUserNotAuthenticated()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var repository = Substitute.For<ITaskRepository>();
        var currentUser = Substitute.For<ICurrentUserService>();
        currentUser.UserId.Returns((Guid?)null);
        var unitOfWork = Substitute.For<ITasksUnitOfWork>();
        var dateTimeProvider = Substitute.For<IDateTimeProvider>();

        var handler = new BulkUpdateTaskStatusCommandHandler(repository, currentUser, unitOfWork, dateTimeProvider);

        var result = await handler.Handle(
            new BulkUpdateTaskStatusCommand(new List<Guid> { Guid.NewGuid() }, TaskStatusEnum.InProgress),
            cancellationToken);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(global::BuildingBlocks.Results.ErrorCodes.UserNotAuthenticated);
        await repository.DidNotReceive().GetByIdsAsync(Arg.Any<List<global::Tasks.Domain.Aggregates.TaskId>>(), Arg.Any<CancellationToken>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "TASKS-P1-CMD-02 BulkAssignTask should assign all tasks and save once")]
    public async Task BulkAssignTask_ShouldAssignAllTasks_AndSave()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var currentUserId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var task1 = CreateTask();
        var task2 = CreateTask();

        var repository = Substitute.For<ITaskRepository>();
        repository
            .GetByIdsAsync(Arg.Any<List<global::Tasks.Domain.Aggregates.TaskId>>(), Arg.Any<CancellationToken>())
            .Returns(new List<TaskAggregate> { task1, task2 });

        var currentUser = Substitute.For<ICurrentUserService>();
        currentUser.UserId.Returns(currentUserId);

        var unitOfWork = Substitute.For<ITasksUnitOfWork>();
        var handler = new BulkAssignTaskCommandHandler(repository, currentUser, unitOfWork);

        var result = await handler.Handle(
            new BulkAssignTaskCommand(new List<Guid> { task1.Id.Value, task2.Id.Value }, assigneeId),
            cancellationToken);

        result.IsSuccess.Should().BeTrue();
        task1.AssigneeId.Should().Be(assigneeId);
        task2.AssigneeId.Should().Be(assigneeId);
        await repository.Received(2).UpdateAsync(Arg.Any<TaskAggregate>(), Arg.Any<CancellationToken>());
        await unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "TASKS-P1-CMD-03 BulkCancelTasks should fail when task list is empty")]
    public async Task BulkCancelTasks_ShouldFail_WhenTaskIdsEmpty()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var repository = Substitute.For<ITaskRepository>();
        var currentUser = Substitute.For<ICurrentUserService>();
        currentUser.UserId.Returns(Guid.NewGuid());
        var unitOfWork = Substitute.For<ITasksUnitOfWork>();

        var handler = new BulkCancelTasksCommandHandler(repository, currentUser, unitOfWork);

        var result = await handler.Handle(new BulkCancelTasksCommand(new List<Guid>()), cancellationToken);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(global::BuildingBlocks.Results.ErrorCodes.TaskBulkEmpty);
        await repository.DidNotReceive().GetByIdsAsync(Arg.Any<List<global::Tasks.Domain.Aggregates.TaskId>>(), Arg.Any<CancellationToken>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "TASKS-P1-CMD-04 AddLabel should fail when task is not found")]
    public async Task AddLabel_ShouldFail_WhenTaskNotFound()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var repository = Substitute.For<ITaskRepository>();
        repository.GetByIdAsync(Arg.Any<global::Tasks.Domain.Aggregates.TaskId>(), Arg.Any<CancellationToken>())
            .Returns((TaskAggregate?)null);

        var unitOfWork = Substitute.For<ITasksUnitOfWork>();
        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        var handler = new AddLabelCommandHandler(repository, unitOfWork, dateTimeProvider);

        var result = await handler.Handle(new AddLabelCommand(Guid.NewGuid(), "Backend", "#3366FF"), cancellationToken);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(global::BuildingBlocks.Results.ErrorCodes.TaskNotFound);
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "TASKS-P1-CMD-05 RemoveLabel should remove existing label and save")]
    public async Task RemoveLabel_ShouldSucceed_WhenLabelExists()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var task = CreateTask();
        task.AddLabel("Urgent", "#FF0000", DateTime.UtcNow).IsSuccess.Should().BeTrue();
        var labelId = task.Labels.Single().Id;

        var repository = Substitute.For<ITaskRepository>();
        repository.GetByIdAsync(Arg.Any<global::Tasks.Domain.Aggregates.TaskId>(), Arg.Any<CancellationToken>())
            .Returns(task);

        var unitOfWork = Substitute.For<ITasksUnitOfWork>();
        var handler = new RemoveLabelCommandHandler(repository, unitOfWork);

        var result = await handler.Handle(new RemoveLabelCommand(task.Id.Value, labelId), cancellationToken);

        result.IsSuccess.Should().BeTrue();
        task.Labels.Should().BeEmpty();
        await repository.Received(1).UpdateAsync(task, Arg.Any<CancellationToken>());
        await unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "TASKS-P1-CMD-06 ReorderChecklistItems should update order and save")]
    public async Task ReorderChecklistItems_ShouldSucceed_WhenIdsAreValid()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var task = CreateTask();
        var requester = Guid.NewGuid();
        var now = DateTime.UtcNow;

        task.AddChecklistItem("First", requester, now).IsSuccess.Should().BeTrue();
        task.AddChecklistItem("Second", requester, now).IsSuccess.Should().BeTrue();
        var reordered = task.ChecklistItems.Select(i => i.Id).Reverse().ToList();

        var repository = Substitute.For<ITaskRepository>();
        repository.GetByIdAsync(Arg.Any<global::Tasks.Domain.Aggregates.TaskId>(), Arg.Any<CancellationToken>())
            .Returns(task);

        var unitOfWork = Substitute.For<ITasksUnitOfWork>();
        var handler = new ReorderChecklistItemsCommandHandler(repository, unitOfWork);

        var result = await handler.Handle(new ReorderChecklistItemsCommand(task.Id.Value, reordered), cancellationToken);

        result.IsSuccess.Should().BeTrue();
        task.ChecklistItems.OrderBy(i => i.Order).Select(i => i.Id).Should().Equal(reordered);
        await repository.Received(1).UpdateAsync(task, Arg.Any<CancellationToken>());
        await unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private static TaskAggregate CreateTask()
    {
        return TaskAggregate.Create(
            organizationId: Guid.NewGuid(),
            teamId: Guid.NewGuid(),
            title: "Command Handler Task",
            description: "Validate command behavior",
            priority: TaskPriority.Medium,
            creatorId: Guid.NewGuid(),
            dueDate: DateTime.UtcNow.AddDays(3),
            utcNow: DateTime.UtcNow).Value;
    }
}
