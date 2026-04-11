using BuildingBlocks.Results;
using Notifications.Application;
using Notifications.Application.Commands.SendNotification;
using Notifications.Application.Queries.GetNotificationSettings;
using Notifications.Application.ReadStores;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Application;
using SharedKernel.Domain.Enums;

namespace UnitTests.Notifications;

public class SendNotificationCommandHandlerTests
{
    private static readonly IDateTimeProvider DateTimeProvider = new TestDateTimeProvider();

    [Fact(DisplayName = "NOTI-P1-01 SendNotification should suppress task notifications when TaskAssignments is disabled")]
    public async Task Handle_ShouldSuppress_WhenTaskAssignmentsDisabled()
    {
        var repository = new InMemoryNotificationRepository();
        var unitOfWork = new TestNotificationsUnitOfWork();
        var settingsStore = new InMemoryNotificationSettingsStore(new NotificationSettingsDto(
            UserId: Guid.NewGuid(),
            EmailNotifications: true,
            PushNotifications: true,
            TaskAssignments: false,
            MeetingInvites: true,
            Comments: true,
            Mentions: true));

        var handler = new SendNotificationCommandHandler(repository, settingsStore, unitOfWork, DateTimeProvider);

        var result = await handler.Handle(new SendNotificationCommand(
            settingsStore.UserId,
            NotificationType.TaskAssigned,
            "Task assigned",
            "You were assigned a task",
            Data: null,
            RelatedEntityType: "Task",
            RelatedEntityId: Guid.NewGuid()),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(Guid.Empty, result.Value);
        Assert.Empty(repository.Added);
    }

    [Fact(DisplayName = "NOTI-P1-02 SendNotification should persist when related preference is enabled")]
    public async Task Handle_ShouldPersist_WhenPreferenceEnabled()
    {
        var repository = new InMemoryNotificationRepository();
        var unitOfWork = new TestNotificationsUnitOfWork();
        var settingsStore = new InMemoryNotificationSettingsStore(new NotificationSettingsDto(
            UserId: Guid.NewGuid(),
            EmailNotifications: true,
            PushNotifications: true,
            TaskAssignments: true,
            MeetingInvites: true,
            Comments: true,
            Mentions: true));

        var handler = new SendNotificationCommandHandler(repository, settingsStore, unitOfWork, DateTimeProvider);

        var result = await handler.Handle(new SendNotificationCommand(
            settingsStore.UserId,
            NotificationType.TaskAssigned,
            "Task assigned",
            "You were assigned a task",
            Data: null,
            RelatedEntityType: "Task",
            RelatedEntityId: Guid.NewGuid()),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Value);
        Assert.Single(repository.Added);
        Assert.Equal(1, unitOfWork.SaveChangesCalls);
    }

    private sealed class InMemoryNotificationSettingsStore : INotificationSettingsStore
    {
        private NotificationSettingsDto _settings;

        public Guid UserId => _settings.UserId;

        public InMemoryNotificationSettingsStore(NotificationSettingsDto settings)
        {
            _settings = settings;
        }

        public Task<NotificationSettingsDto> GetAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult(_settings.UserId == userId ? _settings : _settings with { UserId = userId });

        public Task SetAsync(NotificationSettingsDto settings, CancellationToken cancellationToken = default)
        {
            _settings = settings;
            return Task.CompletedTask;
        }
    }

    private sealed class TestNotificationsUnitOfWork : INotificationsUnitOfWork
    {
        public int SaveChangesCalls { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveChangesCalls++;
            return Task.FromResult(1);
        }
    }

    private sealed class InMemoryNotificationRepository : INotificationRepository
    {
        public List<Notification> Added { get; } = new();

        public Task<Notification?> GetByIdAsync(NotificationId id, CancellationToken cancellationToken = default)
            => Task.FromResult<Notification?>(Added.FirstOrDefault(n => n.Id == id));

        public Task<List<Notification>> GetByUserIdAsync(Guid userId, bool onlyUnread, NotificationType? type, int pageSize, int pageNumber, CancellationToken cancellationToken = default)
            => Task.FromResult(Added.Where(n => n.UserId == userId).ToList());

        public Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult(Added.Count(n => n.UserId == userId && !n.IsRead));

        public Task<List<Notification>> GetUnreadByUserIdAsync(Guid userId, int pageNumber = 1, int pageSize = 50, CancellationToken cancellationToken = default)
            => Task.FromResult(Added.Where(n => n.UserId == userId && !n.IsRead).ToList());

        public Task AddAsync(Notification notification, CancellationToken cancellationToken = default)
        {
            Added.Add(notification);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Notification notification, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task DeleteAsync(Notification notification, CancellationToken cancellationToken = default)
        {
            Added.Remove(notification);
            return Task.CompletedTask;
        }

        public Task MarkAllAsReadAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<int> ClearOldReadNotificationsAsync(Guid userId, DateTime cutoffDate, CancellationToken cancellationToken = default)
            => Task.FromResult(0);

        public Task<int> DeleteExpiredNotificationsAsync(DateTime cutoffDate, CancellationToken cancellationToken = default)
            => Task.FromResult(0);
    }

    private sealed class TestDateTimeProvider : IDateTimeProvider
    {
        public DateTime UtcNow => DateTime.UtcNow;
        public DateTime Now => DateTime.Now;
        public DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);
    }
}
