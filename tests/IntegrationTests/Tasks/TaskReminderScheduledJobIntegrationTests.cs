using BuildingBlocks.Results;
using BuildingBlocks.ScheduledJobs;
using FluentAssertions;
using Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;
using System.Text.Json;
using Tasks.Application.Events;
using Tasks.Domain.Entities;
using Tasks.Domain.Events;
using Tasks.Domain.Repositories;
using TaskAggregate = Tasks.Domain.Aggregates.Task;
using TaskId = Tasks.Domain.Aggregates.TaskId;
using OutboxDbContext = BuildingBlocks.Outbox.OutboxDbContext;

namespace IntegrationTests.Tasks;

public sealed class TaskReminderScheduledJobIntegrationTests
{
    [Fact(DisplayName = "PHASE5-REM-01 Reminder set should persist jobs and execute via scheduled job processor")]
    public async Task ReminderSet_ShouldPersistAndProcessReminderJobs()
    {
        await using var dbContext = CreateOutboxDbContext();
        var scheduledJobRepository = new ScheduledJobRepository(dbContext);

        var assigneeId = Guid.NewGuid();
        var task = CreateTask(assigneeId);
        var taskRepository = new StubTaskRepository(task);
        var userIdentityService = new StubUserIdentityIntegrationService(
            new IntegrationUserInfo(assigneeId, "assignee@workhub.local", "A", "User", UserStatus.Active));

        var reminderAt = DateTime.UtcNow.AddMinutes(-1);
        var reminderSetHandler = new TaskReminderSetEventHandler(
            scheduledJobRepository,
            NullLogger<TaskReminderSetEventHandler>.Instance,
            taskRepository,
            userIdentityService);

        await reminderSetHandler.Handle(
            new TaskReminderSetDomainEvent(task.Id.Value, reminderAt, assigneeId),
            CancellationToken.None);

        var pendingJobs = await scheduledJobRepository.GetByEntityAsync("Task", task.Id.Value, CancellationToken.None);
        pendingJobs.Should().HaveCount(2);
        pendingJobs.Should().OnlyContain(job => job.Status == ScheduledJobStatus.Pending);
        pendingJobs.Select(job => job.JobType).Should().BeEquivalentTo([JobTypes.TaskReminder, JobTypes.PushNotification]);

        var emailHandler = new RecordingScheduledJobHandler(JobTypes.TaskReminder);
        var pushHandler = new RecordingScheduledJobHandler(JobTypes.PushNotification);
        var serviceProvider = new ServiceCollection()
            .AddSingleton<IScheduledJobHandler>(emailHandler)
            .AddSingleton<IScheduledJobHandler>(pushHandler)
            .BuildServiceProvider();

        var processor = new ScheduledJobProcessor(
            scheduledJobRepository,
            serviceProvider,
            NullLogger<ScheduledJobProcessor>.Instance);

        var processedCount = await processor.ProcessAsync(batchSize: 10, CancellationToken.None);

        processedCount.Should().Be(2);
        emailHandler.HandledJobs.Should().HaveCount(1);
        pushHandler.HandledJobs.Should().HaveCount(1);

        using (var emailPayloadDocument = JsonDocument.Parse(emailHandler.HandledJobs[0].Payload))
        {
            emailPayloadDocument.RootElement.GetProperty("userEmail").GetString().Should().Be("assignee@workhub.local");
            emailPayloadDocument.RootElement.GetProperty("taskId").GetGuid().Should().Be(task.Id.Value);
        }

        var persistedJobs = await scheduledJobRepository.GetByEntityAsync("Task", task.Id.Value, CancellationToken.None);
        persistedJobs.Should().OnlyContain(job => job.Status == ScheduledJobStatus.Completed);
    }

    [Fact(DisplayName = "PHASE5-REM-02 Reminder removed should cancel pending scheduled jobs")]
    public async Task ReminderRemoved_ShouldCancelPendingReminderJobs()
    {
        await using var dbContext = CreateOutboxDbContext();
        var scheduledJobRepository = new ScheduledJobRepository(dbContext);

        var requesterId = Guid.NewGuid();
        var task = CreateTask(requesterId);
        var taskRepository = new StubTaskRepository(task);
        var userIdentityService = new StubUserIdentityIntegrationService(
            new IntegrationUserInfo(requesterId, "owner@workhub.local", "Owner", "User", UserStatus.Active));

        var reminderAt = DateTime.UtcNow.AddMinutes(10);
        var reminderSetHandler = new TaskReminderSetEventHandler(
            scheduledJobRepository,
            NullLogger<TaskReminderSetEventHandler>.Instance,
            taskRepository,
            userIdentityService);

        await reminderSetHandler.Handle(
            new TaskReminderSetDomainEvent(task.Id.Value, reminderAt, requesterId),
            CancellationToken.None);

        var reminderRemovedHandler = new TaskReminderRemovedEventHandler(
            scheduledJobRepository,
            NullLogger<TaskReminderRemovedEventHandler>.Instance);

        await reminderRemovedHandler.Handle(
            new TaskReminderRemovedDomainEvent(task.Id.Value, requesterId),
            CancellationToken.None);

        var jobs = await scheduledJobRepository.GetByEntityAsync("Task", task.Id.Value, CancellationToken.None);
        jobs.Should().HaveCount(2);
        jobs.Should().OnlyContain(job => job.Status == ScheduledJobStatus.Cancelled);
    }

    private static OutboxDbContext CreateOutboxDbContext()
    {
        var options = new DbContextOptionsBuilder<OutboxDbContext>()
            .UseInMemoryDatabase($"scheduled-jobs-{Guid.NewGuid():N}")
            .Options;

        return new OutboxDbContext(options);
    }

    private static TaskAggregate CreateTask(Guid creatorId)
    {
        var result = TaskAggregate.Create(
            organizationId: Guid.NewGuid(),
            teamId: null,
            title: "Integration Reminder Task",
            description: "Validate reminder scheduling",
            priority: TaskPriority.Medium,
            creatorId: creatorId,
            dueDate: DateTime.UtcNow.AddDays(2),
            utcNow: DateTime.UtcNow);

        result.IsSuccess.Should().BeTrue();
        return result.Value;
    }

    private sealed class RecordingScheduledJobHandler : IScheduledJobHandler
    {
        public RecordingScheduledJobHandler(string jobType)
        {
            JobType = jobType;
        }

        public string JobType { get; }

        public List<ScheduledJob> HandledJobs { get; } = new();

        public Task HandleAsync(ScheduledJob job, CancellationToken cancellationToken = default)
        {
            HandledJobs.Add(job);
            return Task.CompletedTask;
        }
    }

    private sealed class StubTaskRepository : ITaskRepository
    {
        private readonly TaskAggregate _task;

        public StubTaskRepository(TaskAggregate task)
        {
            _task = task;
        }

        public Task<TaskAggregate?> GetByIdAsync(TaskId id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<TaskAggregate?>(id.Value == _task.Id.Value ? _task : null);
        }

        public Task<List<TaskAggregate>> GetByIdsAsync(List<TaskId> ids, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<List<TaskAggregate>> GetByOrganizationIdAsync(Guid organizationId, int pageNumber = 1, int pageSize = 100, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<List<TaskAggregate>> GetByTeamIdAsync(Guid teamId, int pageNumber = 1, int pageSize = 100, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<List<TaskAggregate>> GetByAssigneeIdAsync(Guid assigneeId, int pageNumber = 1, int pageSize = 100, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task AddAsync(TaskAggregate task, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task UpdateAsync(TaskAggregate task, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<bool> ExistsByTitleAsync(Guid organizationId, string title, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<TaskAggregate?> GetByIdWithBlockersAsync(TaskId id, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<List<TaskAggregate>> GetOverdueAsync(DateTime utcNow, int batchSize = 500, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<TaskDependency>> GetAllDependenciesAsync(Guid organizationId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class StubUserIdentityIntegrationService : IUserIdentityIntegrationService
    {
        private readonly IntegrationUserInfo _user;

        public StubUserIdentityIntegrationService(IntegrationUserInfo user)
        {
            _user = user;
        }

        public Task<Result<IntegrationUserInfo>> AuthenticateAsync(string email, string password, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<IntegrationUserInfo?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult<IntegrationUserInfo?>(_user.UserId == userId ? _user : null);

        public Task<bool> ExistsAsync(Guid userId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<Result<Guid>> RegisterAsync(string email, string firstName, string lastName, string password, string? phoneNumber, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<Result> ChangePasswordAsync(Guid userId, string oldPassword, string newPassword, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<PasswordResetRequestResult> GeneratePasswordResetTokenAsync(string email, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<Result<Guid>> ResetPasswordAsync(string resetToken, string newPassword, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<Result> VerifyEmailAsync(Guid userId, string verificationToken, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<Result> ResendVerificationAsync(string email, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<VerificationStatusResult> GetVerificationStatusAsync(string email, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}
