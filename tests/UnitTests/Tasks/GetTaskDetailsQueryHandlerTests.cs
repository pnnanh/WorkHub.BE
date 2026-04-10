using FluentAssertions;
using NSubstitute;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;
using Tasks.Application.Queries.GetTaskDetails;
using Tasks.Domain.Repositories;

namespace UnitTests.Tasks;

public class GetTaskDetailsQueryHandlerTests
{
    [Fact(DisplayName = "TASKS-P1-DETAILS-01 GetTaskDetails should map creator and assignee display names")]
    public async System.Threading.Tasks.Task Handle_ShouldMapCreatorAndAssigneeNames()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var creatorId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var task = CreateTask(creatorId, assigneeId);

        var taskRepository = Substitute.For<ITaskRepository>();
        taskRepository.GetByIdAsync(Arg.Any<global::Tasks.Domain.Aggregates.TaskId>(), Arg.Any<CancellationToken>())
            .Returns(task);

        var userIdentityIntegrationService = Substitute.For<IUserIdentityIntegrationService>();
        userIdentityIntegrationService.GetByIdAsync(creatorId, Arg.Any<CancellationToken>())
            .Returns(new IntegrationUserInfo(
                creatorId,
                "creator@workhub.local",
                "Ada",
                "Lovelace",
                UserStatus.Active));
        userIdentityIntegrationService.GetByIdAsync(assigneeId, Arg.Any<CancellationToken>())
            .Returns(new IntegrationUserInfo(
                assigneeId,
                "assignee@workhub.local",
                "Grace",
                "Hopper",
                UserStatus.Active));

        var handler = new GetTaskDetailsQueryHandler(taskRepository, userIdentityIntegrationService);

        var result = await handler.Handle(new GetTaskDetailsQuery(task.Id.Value), cancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.CreatorName.Should().Be("Ada Lovelace");
        result.Value.AssigneeName.Should().Be("Grace Hopper");
    }

    [Fact(DisplayName = "TASKS-P1-DETAILS-02 GetTaskDetails should fallback to email when user name is empty")]
    public async System.Threading.Tasks.Task Handle_ShouldFallbackToEmail_WhenNameIsEmpty()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var creatorId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var task = CreateTask(creatorId, assigneeId);

        var taskRepository = Substitute.For<ITaskRepository>();
        taskRepository.GetByIdAsync(Arg.Any<global::Tasks.Domain.Aggregates.TaskId>(), Arg.Any<CancellationToken>())
            .Returns(task);

        var userIdentityIntegrationService = Substitute.For<IUserIdentityIntegrationService>();
        userIdentityIntegrationService.GetByIdAsync(creatorId, Arg.Any<CancellationToken>())
            .Returns(new IntegrationUserInfo(
                creatorId,
                "creator.fallback@workhub.local",
                string.Empty,
                string.Empty,
                UserStatus.Active));
        userIdentityIntegrationService.GetByIdAsync(assigneeId, Arg.Any<CancellationToken>())
            .Returns(new IntegrationUserInfo(
                assigneeId,
                "assignee.fallback@workhub.local",
                "",
                "",
                UserStatus.Active));

        var handler = new GetTaskDetailsQueryHandler(taskRepository, userIdentityIntegrationService);

        var result = await handler.Handle(new GetTaskDetailsQuery(task.Id.Value), cancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.CreatorName.Should().Be("creator.fallback@workhub.local");
        result.Value.AssigneeName.Should().Be("assignee.fallback@workhub.local");
    }

    private static global::Tasks.Domain.Aggregates.Task CreateTask(Guid creatorId, Guid assigneeId)
    {
        var task = global::Tasks.Domain.Aggregates.Task.Create(
            organizationId: Guid.NewGuid(),
            teamId: Guid.NewGuid(),
            title: "Task Details Mapping",
            description: "Validate creator/assignee identity mapping",
            priority: TaskPriority.High,
            creatorId: creatorId,
            dueDate: DateTime.UtcNow.AddDays(1),
            utcNow: DateTime.UtcNow).Value;

        task.Assign(assigneeId, creatorId);
        return task;
    }
}
