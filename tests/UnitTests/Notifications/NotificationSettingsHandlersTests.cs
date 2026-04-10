using BuildingBlocks.Results;
using FluentAssertions;
using NSubstitute;
using Notifications.Application.Commands.UpdateNotificationSettings;
using Notifications.Application.Queries.GetNotificationSettings;
using Notifications.Application.Queries.GetNotificationStatistics;
using Notifications.Application.ReadStores;
using SharedKernel.Interfaces;

namespace UnitTests.Notifications;

public class NotificationSettingsHandlersTests
{
    [Fact(DisplayName = "NOTI-P1-03 Get settings should fail when user is not authenticated")]
    public async Task GetSettings_ShouldFail_WhenUserNotAuthenticated()
    {
        var settingsStore = Substitute.For<INotificationSettingsStore>();
        var currentUserService = Substitute.For<ICurrentUserService>();
        currentUserService.UserId.Returns((Guid?)null);

        var handler = new GetNotificationSettingsQueryHandler(settingsStore, currentUserService);

        var result = await handler.Handle(new GetNotificationSettingsQuery(Guid.NewGuid()), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ErrorCodes.UserNotAuthenticated);
        await settingsStore.DidNotReceive().GetAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "NOTI-P1-04 Get settings should fail when requesting other user's settings")]
    public async Task GetSettings_ShouldFail_WhenUserMismatch()
    {
        var currentUserId = Guid.NewGuid();
        var requestedUserId = Guid.NewGuid();

        var settingsStore = Substitute.For<INotificationSettingsStore>();
        var currentUserService = Substitute.For<ICurrentUserService>();
        currentUserService.UserId.Returns(currentUserId);

        var handler = new GetNotificationSettingsQueryHandler(settingsStore, currentUserService);

        var result = await handler.Handle(new GetNotificationSettingsQuery(requestedUserId), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ErrorCodes.NotificationNotFound);
        await settingsStore.DidNotReceive().GetAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "NOTI-P1-05 Update settings should fail when requesting other user's settings")]
    public async Task UpdateSettings_ShouldFail_WhenUserMismatch()
    {
        var currentUserId = Guid.NewGuid();
        var requestedUserId = Guid.NewGuid();

        var settingsStore = Substitute.For<INotificationSettingsStore>();
        var currentUserService = Substitute.For<ICurrentUserService>();
        currentUserService.UserId.Returns(currentUserId);

        var handler = new UpdateNotificationSettingsCommandHandler(settingsStore, currentUserService);

        var result = await handler.Handle(
            new UpdateNotificationSettingsCommand(
                requestedUserId,
                EmailNotifications: true,
                PushNotifications: true,
                TaskAssignments: true,
                MeetingInvites: true,
                Comments: false,
                Mentions: true),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ErrorCodes.NotificationNotFound);
        await settingsStore.DidNotReceive().SetAsync(Arg.Any<NotificationSettingsDto>(), Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "NOTI-P1-06 Update settings should persist when user matches current user")]
    public async Task UpdateSettings_ShouldPersist_WhenUserMatches()
    {
        var currentUserId = Guid.NewGuid();

        var settingsStore = Substitute.For<INotificationSettingsStore>();
        settingsStore.SetAsync(Arg.Any<NotificationSettingsDto>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var currentUserService = Substitute.For<ICurrentUserService>();
        currentUserService.UserId.Returns(currentUserId);

        var handler = new UpdateNotificationSettingsCommandHandler(settingsStore, currentUserService);

        var result = await handler.Handle(
            new UpdateNotificationSettingsCommand(
                currentUserId,
                EmailNotifications: false,
                PushNotifications: true,
                TaskAssignments: false,
                MeetingInvites: true,
                Comments: false,
                Mentions: true),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await settingsStore.Received(1).SetAsync(
            Arg.Is<NotificationSettingsDto>(x =>
                x.UserId == currentUserId
                && !x.EmailNotifications
                && x.PushNotifications
                && !x.TaskAssignments
                && x.MeetingInvites
                && !x.Comments
                && x.Mentions),
            Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "NOTI-P1-07 Get statistics should fail when requesting another user")]
    public async Task GetStatistics_ShouldFail_WhenUserMismatch()
    {
        var currentUserId = Guid.NewGuid();
        var requestedUserId = Guid.NewGuid();

        var readStore = Substitute.For<INotificationReadStore>();
        var currentUserService = Substitute.For<ICurrentUserService>();
        currentUserService.UserId.Returns(currentUserId);

        var handler = new GetNotificationStatisticsQueryHandler(readStore, currentUserService);

        var result = await handler.Handle(new GetNotificationStatisticsQuery(requestedUserId), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ErrorCodes.NotificationNotFound);
        await readStore.DidNotReceive().GetStatisticsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }
}