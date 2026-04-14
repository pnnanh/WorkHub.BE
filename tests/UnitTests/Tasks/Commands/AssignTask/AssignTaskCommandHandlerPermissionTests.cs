using FluentAssertions;
using NSubstitute;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;
using Tasks.Application.Commands.AssignTask;
using Tasks.Domain.Repositories;
using Xunit;
using TaskId = Tasks.Domain.Aggregates.TaskId;

namespace Tasks.Application.Tests.Commands.AssignTask;

public sealed class AssignTaskCommandHandlerPermissionTests
{
    private readonly ITaskRepository _taskRepository = Substitute.For<ITaskRepository>();
    private readonly ICurrentUserService _currentUserService = Substitute.For<ICurrentUserService>();
    private readonly IOrganizationMembershipIntegrationService _orgMembership = Substitute.For<IOrganizationMembershipIntegrationService>();
    private readonly ITeamMembershipIntegrationService _teamMembership = Substitute.For<ITeamMembershipIntegrationService>();
    private readonly IUserIdentityIntegrationService _identity = Substitute.For<IUserIdentityIntegrationService>();
    private readonly ITasksUnitOfWork _unitOfWork = Substitute.For<ITasksUnitOfWork>();

    [Fact]
    public async System.Threading.Tasks.Task Should_Fail_When_Assignee_Not_In_Organization()
    {
        var orgId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var actorId = Guid.NewGuid();

        var task = CreateTask(orgId, teamId: null, actorId);

        _currentUserService.UserId.Returns(actorId);
        _taskRepository.GetByIdAsync(TaskId.From(taskId), Arg.Any<CancellationToken>())
            .Returns(task);
        _identity.GetByIdAsync(assigneeId, Arg.Any<CancellationToken>())
            .Returns(new IntegrationUserInfo(assigneeId, "a@x.com", "A", "B", UserStatus.Active));
        _orgMembership.IsUserMemberOfOrganizationAsync(orgId, assigneeId, Arg.Any<CancellationToken>())
            .Returns(false);

        var handler = NewHandler();

        var result = await handler.Handle(new AssignTaskCommand(taskId, assigneeId), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(BuildingBlocks.Results.ErrorCodes.TaskAssigneeNotInOrganization);
    }

    [Fact]
    public async System.Threading.Tasks.Task Should_Fail_When_Assignee_Not_In_Team_For_TeamScoped_Task()
    {
        var orgId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var actorId = Guid.NewGuid();

        var task = CreateTask(orgId, teamId, actorId);

        _currentUserService.UserId.Returns(actorId);
        _taskRepository.GetByIdAsync(TaskId.From(taskId), Arg.Any<CancellationToken>())
            .Returns(task);
        _identity.GetByIdAsync(assigneeId, Arg.Any<CancellationToken>())
            .Returns(new IntegrationUserInfo(assigneeId, "a@x.com", "A", "B", UserStatus.Active));
        _orgMembership.IsUserMemberOfOrganizationAsync(orgId, assigneeId, Arg.Any<CancellationToken>())
            .Returns(true);
        _teamMembership.IsUserMemberOfTeamAsync(teamId, assigneeId, Arg.Any<CancellationToken>())
            .Returns(false);

        var handler = NewHandler();

        var result = await handler.Handle(new AssignTaskCommand(taskId, assigneeId), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(BuildingBlocks.Results.ErrorCodes.TaskAssigneeNotInTeam);
    }

    [Fact]
    public async System.Threading.Tasks.Task Should_Succeed_When_Assignee_In_Org_And_Team()
    {
        var orgId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var actorId = Guid.NewGuid();

        var task = CreateTask(orgId, teamId, actorId);

        _currentUserService.UserId.Returns(actorId);
        _taskRepository.GetByIdAsync(TaskId.From(taskId), Arg.Any<CancellationToken>())
            .Returns(task);
        _identity.GetByIdAsync(assigneeId, Arg.Any<CancellationToken>())
            .Returns(new IntegrationUserInfo(assigneeId, "a@x.com", "A", "B", UserStatus.Active));
        _orgMembership.IsUserMemberOfOrganizationAsync(orgId, assigneeId, Arg.Any<CancellationToken>())
            .Returns(true);
        _teamMembership.IsUserMemberOfTeamAsync(teamId, assigneeId, Arg.Any<CancellationToken>())
            .Returns(true);

        var handler = NewHandler();

        var result = await handler.Handle(new AssignTaskCommand(taskId, assigneeId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _taskRepository.Received(1).UpdateAsync(task, Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async System.Threading.Tasks.Task Should_Succeed_For_Personal_Task_When_Assignee_In_Org()
    {
        var orgId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var actorId = Guid.NewGuid();

        var task = CreateTask(orgId, teamId: null, actorId);

        _currentUserService.UserId.Returns(actorId);
        _taskRepository.GetByIdAsync(TaskId.From(taskId), Arg.Any<CancellationToken>())
            .Returns(task);
        _identity.GetByIdAsync(assigneeId, Arg.Any<CancellationToken>())
            .Returns(new IntegrationUserInfo(assigneeId, "a@x.com", "A", "B", UserStatus.Active));
        _orgMembership.IsUserMemberOfOrganizationAsync(orgId, assigneeId, Arg.Any<CancellationToken>())
            .Returns(true);

        var handler = NewHandler();

        var result = await handler.Handle(new AssignTaskCommand(taskId, assigneeId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _teamMembership.DidNotReceiveWithAnyArgs().IsUserMemberOfTeamAsync(
            default,
            default,
            TestContext.Current.CancellationToken);
    }

    private AssignTaskCommandHandler NewHandler() =>
        new(
            _taskRepository,
            _currentUserService,
            _orgMembership,
            _teamMembership,
            _identity,
            _unitOfWork);

    private static Tasks.Domain.Aggregates.Task CreateTask(Guid orgId, Guid? teamId, Guid creatorId)
    {
        var result = Tasks.Domain.Aggregates.Task.Create(
            orgId,
            teamId,
            "Test Task",
            "Desc",
            TaskPriority.Medium,
            creatorId,
            DateTime.UtcNow.AddDays(2),
            DateTime.UtcNow);

        return result.Value;
    }
}
