using BuildingBlocks.Results;
using FluentAssertions;
using NSubstitute;
using Tasks.Application.Queries.GetTaskHistory;
using Tasks.Application.ReadStores;
using Tasks.Domain.Repositories;
using SharedKernel.Domain.Enums;
using Tasks.Domain.Aggregates;
using TaskAggregate = Tasks.Domain.Aggregates.Task;

namespace UnitTests.Tasks;

public class GetTaskHistoryQueryHandlerTests
{
    [Fact(DisplayName = "TASKS-P1-HIST-01 GetTaskHistory should fail when task does not exist")]
    public async System.Threading.Tasks.Task Handle_ShouldFail_WhenTaskNotFound()
    {
        var taskRepository = Substitute.For<ITaskRepository>();
        taskRepository.GetByIdAsync(Arg.Any<TaskId>(), Arg.Any<CancellationToken>())
            .Returns((TaskAggregate?)null);

        var readStore = Substitute.For<ITasksReadStore>();
        var handler = new GetTaskHistoryQueryHandler(taskRepository, readStore);

        var result = await handler.Handle(new GetTaskHistoryQuery(Guid.NewGuid()), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ErrorCodes.TaskNotFound);
        await readStore.DidNotReceive().GetHistoryAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "TASKS-P1-HIST-02 GetTaskHistory should return timeline from read store")]
    public async System.Threading.Tasks.Task Handle_ShouldReturnHistory_WhenTaskExists()
    {
        var taskId = Guid.NewGuid();
        var task = CreateTask();

        var taskRepository = Substitute.For<ITaskRepository>();
        taskRepository.GetByIdAsync(TaskId.From(taskId), Arg.Any<CancellationToken>())
            .Returns(task);

        var expected = new List<TaskHistoryDto>
        {
            new(
                Id: Guid.NewGuid(),
                TaskId: taskId,
                UserId: Guid.NewGuid(),
                UserName: "Owner",
                Action: "StatusChanged",
                OldValue: "ToDo",
                NewValue: "InProgress",
                ChangedAt: new DateTime(2026, 4, 10, 8, 0, 0, DateTimeKind.Utc))
        };

        var readStore = Substitute.For<ITasksReadStore>();
        readStore.GetHistoryAsync(taskId, Arg.Any<CancellationToken>())
            .Returns(expected);

        var handler = new GetTaskHistoryQueryHandler(taskRepository, readStore);

        var result = await handler.Handle(new GetTaskHistoryQuery(taskId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().ContainSingle();
        result.Value[0].Action.Should().Be("StatusChanged");
    }

    private static TaskAggregate CreateTask()
    {
        return TaskAggregate.Create(
            organizationId: Guid.NewGuid(),
            teamId: Guid.NewGuid(),
            title: "History Task",
            description: "desc",
            priority: TaskPriority.High,
            creatorId: Guid.NewGuid(),
            dueDate: DateTime.UtcNow.AddDays(1),
            utcNow: DateTime.UtcNow).Value;
    }
}
