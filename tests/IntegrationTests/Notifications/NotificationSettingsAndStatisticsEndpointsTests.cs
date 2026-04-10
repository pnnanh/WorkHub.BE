using BuildingBlocks.Results;
using FluentAssertions;
using IntegrationTests.Testing;
using Notifications.Application.Commands.UpdateNotificationSettings;
using Notifications.Application.Queries.GetNotificationSettings;
using Notifications.Application.Queries.GetNotificationStatistics;
using System.Net;

namespace IntegrationTests.Notifications;

public class NotificationSettingsAndStatisticsEndpointsTests
{
    [Fact(DisplayName = "NOTI-INT-01 Update settings endpoint dispatches command")]
    public async Task UpdateSettings_ShouldReturnNoContent()
    {
        var userId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            UpdateNotificationSettingsCommand command when command.UserId == userId => Result.Success(),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.PutAsJsonAsyncCt("/api/v1/notifications/settings", new
        {
            userId,
            emailNotifications = true,
            pushNotifications = true,
            taskAssignments = true,
            meetingInvites = true,
            comments = false,
            mentions = true
        });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact(DisplayName = "NOTI-INT-02 Get settings endpoint dispatches query")]
    public async Task GetSettings_ShouldReturnOk()
    {
        var userId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            GetNotificationSettingsQuery query when query.UserId == userId => Result<NotificationSettingsDto>.Success(
                new NotificationSettingsDto(
                    userId,
                    EmailNotifications: true,
                    PushNotifications: true,
                    TaskAssignments: true,
                    MeetingInvites: true,
                    Comments: false,
                    Mentions: true)),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.GetAsyncCt($"/api/v1/notifications/settings/{userId}");

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain("emailNotifications");
        body.Should().Contain("mentions");
    }

    [Fact(DisplayName = "NOTI-INT-03 Get statistics endpoint dispatches query")]
    public async Task GetStatistics_ShouldReturnOk()
    {
        var userId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            GetNotificationStatisticsQuery query when query.UserId == userId => Result<NotificationStatisticsDto>.Success(
                new NotificationStatisticsDto(
                    TotalNotifications: 25,
                    UnreadNotifications: 7,
                    ReadNotifications: 18,
                    TodayNotifications: 3,
                    NotificationsByType: new Dictionary<string, int>
                    {
                        ["Info"] = 10,
                        ["Warning"] = 5
                    })),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.GetAsyncCt($"/api/v1/notifications/statistics?userId={userId}");

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain("totalNotifications");
        body.Should().Contain("notificationsByType");
    }
}
