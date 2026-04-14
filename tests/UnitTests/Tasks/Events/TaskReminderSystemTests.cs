using BuildingBlocks.ScheduledJobs;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using NSubstitute;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;
using Tasks.Application.Events;
using Tasks.Domain.Events;
using Tasks.Domain.Repositories;
using Xunit;
using TaskId = Tasks.Domain.Aggregates.TaskId;

namespace Tasks.Application.Tests.Events;

public sealed class TaskReminderSystemTests
{
    private readonly IScheduledJobRepository _scheduledJobRepository = Substitute.For<IScheduledJobRepository>();
    private readonly ITaskRepository _taskRepository = Substitute.For<ITaskRepository>();
    private readonly IUserIdentityIntegrationService _userIdentityIntegrationService = Substitute.For<IUserIdentityIntegrationService>();
    private readonly ILogger<TaskReminderSetEventHandler> _setLogger = Substitute.For<ILogger<TaskReminderSetEventHandler>>();
    private readonly ILogger<TaskReminderRemovedEventHandler> _removeLogger = Substitute.For<ILogger<TaskReminderRemovedEventHandler>>();

    [Fact]
    public async System.Threading.Tasks.Task SetReminder_Should_Create_Email_And_Push_Jobs()
    {
        var taskId = Guid.NewGuid();
        var creatorId = Guid.NewGuid();
        var reminderAt = DateTime.UtcNow.AddMinutes(30);
        var task = CreateTask(Guid.NewGuid(), null, creatorId);

        _taskRepository.GetByIdAsync(TaskId.From(taskId), Arg.Any<CancellationToken>())
            .Returns(task);
        _userIdentityIntegrationService.GetByIdAsync(creatorId, Arg.Any<CancellationToken>())
            .Returns(new IntegrationUserInfo(creatorId, "assignee@example.com", "A", "B", UserStatus.Active));

        var handler = new TaskReminderSetEventHandler(_scheduledJobRepository, _setLogger, _taskRepository, _userIdentityIntegrationService);
        var @event = new TaskReminderSetDomainEvent(taskId, reminderAt, creatorId);

        await handler.Handle(@event, CancellationToken.None);

        await _scheduledJobRepository.Received(2).AddAsync(Arg.Any<ScheduledJob>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async System.Threading.Tasks.Task SetReminder_Should_Not_Create_Jobs_When_Task_Not_Found()
    {
        var taskId = Guid.NewGuid();
        var requester = Guid.NewGuid();

        _taskRepository.GetByIdAsync(TaskId.From(taskId), Arg.Any<CancellationToken>())
            .Returns((Tasks.Domain.Aggregates.Task?)null);

        var handler = new TaskReminderSetEventHandler(_scheduledJobRepository, _setLogger, _taskRepository, _userIdentityIntegrationService);

        await handler.Handle(new TaskReminderSetDomainEvent(taskId, DateTime.UtcNow.AddMinutes(15), requester), CancellationToken.None);

        await _scheduledJobRepository.DidNotReceiveWithAnyArgs().AddAsync(
            default!,
            TestContext.Current.CancellationToken);
    }

    [Fact]
    public async System.Threading.Tasks.Task RemoveReminder_Should_Cancel_By_Entity()
    {
        var taskId = Guid.NewGuid();
        var requester = Guid.NewGuid();

        var handler = new TaskReminderRemovedEventHandler(_scheduledJobRepository, _removeLogger);

        await handler.Handle(new TaskReminderRemovedDomainEvent(taskId, requester), CancellationToken.None);

        await _scheduledJobRepository.Received(1)
            .CancelByEntityAsync("Task", taskId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async System.Threading.Tasks.Task SetReminder_Should_Create_Correlated_Jobs_With_Task_Entity_Metadata()
    {
        var taskId = Guid.NewGuid();
        var creatorId = Guid.NewGuid();
        var reminderAt = DateTime.UtcNow.AddMinutes(20);
        var task = CreateTask(Guid.NewGuid(), null, creatorId);

        _taskRepository.GetByIdAsync(TaskId.From(taskId), Arg.Any<CancellationToken>())
            .Returns(task);
        _userIdentityIntegrationService.GetByIdAsync(creatorId, Arg.Any<CancellationToken>())
            .Returns(new IntegrationUserInfo(creatorId, "assignee@example.com", "A", "B", UserStatus.Active));

        ScheduledJob? first = null;
        ScheduledJob? second = null;
        var count = 0;

        _scheduledJobRepository
            .When(x => x.AddAsync(Arg.Any<ScheduledJob>(), Arg.Any<CancellationToken>()))
            .Do(ci =>
            {
                count++;
                var job = ci.Arg<ScheduledJob>();
                if (count == 1)
                {
                    first = job;
                }
                else
                {
                    second = job;
                }
            });

        var handler = new TaskReminderSetEventHandler(_scheduledJobRepository, _setLogger, _taskRepository, _userIdentityIntegrationService);

        await handler.Handle(new TaskReminderSetDomainEvent(taskId, reminderAt, creatorId), CancellationToken.None);

        first.Should().NotBeNull();
        second.Should().NotBeNull();
        first!.EntityType.Should().Be("Task");
        second!.EntityType.Should().Be("Task");
        first.EntityId.Should().Be(taskId);
        second.EntityId.Should().Be(taskId);
    }

    private static Tasks.Domain.Aggregates.Task CreateTask(Guid orgId, Guid? teamId, Guid creatorId)
    {
        var result = Tasks.Domain.Aggregates.Task.Create(
            orgId,
            teamId,
            "Reminder Task",
            "Desc",
            SharedKernel.Domain.Enums.TaskPriority.Medium,
            creatorId,
            DateTime.UtcNow.AddDays(1),
            DateTime.UtcNow);

        return result.Value;
    }
}
