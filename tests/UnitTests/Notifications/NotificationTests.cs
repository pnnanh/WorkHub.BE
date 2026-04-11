using FluentAssertions;
using Notifications.Domain.Aggregates;
using SharedKernel.Domain.Enums;

namespace UnitTests.Notifications;

public class NotificationTests
{
    [Fact(DisplayName = "NOTI-P0-01 Notification creation should validate title and message")]
    public void Create_ShouldFail_WhenTitleIsEmpty()
    {
        var result = Notification.Create(
            userId: Guid.NewGuid(),
            type: NotificationType.TaskAssigned,
            title: string.Empty,
            message: "message",
            utcNow: DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Notification.TitleRequired");
    }

    [Fact(DisplayName = "NOTI-P0-01 Notification creation should validate message required")]
    public void Create_ShouldFail_WhenMessageIsEmpty()
    {
        var result = Notification.Create(
            userId: Guid.NewGuid(),
            type: NotificationType.TaskAssigned,
            title: "Title",
            message: string.Empty,
            utcNow: DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Notification.MessageRequired");
    }

    [Fact(DisplayName = "NOTI-P0-01 Notification creation should validate user id")]
    public void Create_ShouldFail_WhenUserIdIsEmpty()
    {
        var result = Notification.Create(
            userId: Guid.Empty,
            type: NotificationType.TaskAssigned,
            title: "Title",
            message: "Message",
            utcNow: DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Notification.InvalidUserId");
    }

    [Fact(DisplayName = "NOTI-P0-02 Mark read should update read state")]
    public void MarkAsRead_ShouldSetReadState_WhenUnread()
    {
        var notification = Notification.Create(Guid.NewGuid(), NotificationType.TaskAssigned, "Title", "Message", DateTime.UtcNow).Value;

        var result = notification.MarkAsRead(DateTime.UtcNow);

        result.IsSuccess.Should().BeTrue();
        notification.IsRead.Should().BeTrue();
        notification.ReadAt.Should().NotBeNull();
    }

    [Fact(DisplayName = "NOTI-P0-02 Mark read should fail when already read")]
    public void MarkAsRead_ShouldFail_WhenAlreadyRead()
    {
        var notification = Notification.Create(Guid.NewGuid(), NotificationType.TaskAssigned, "Title", "Message", DateTime.UtcNow).Value;
        notification.MarkAsRead(DateTime.UtcNow);

        var result = notification.MarkAsRead(DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Notification.AlreadyRead");
    }

    [Fact(DisplayName = "NOTI-P0-01 Notification should report expired status by expiry timestamp")]
    public void IsExpired_ShouldReturnTrue_WhenExpiryInPast()
    {
        var notification = Notification.Create(
            userId: Guid.NewGuid(),
            type: NotificationType.MeetingReminder,
            title: "Expired",
            message: "Message",
            utcNow: DateTime.UtcNow,
            expiresAt: DateTime.UtcNow.AddSeconds(-1)).Value;

        notification.IsExpired(DateTime.UtcNow).Should().BeTrue();
    }
}
