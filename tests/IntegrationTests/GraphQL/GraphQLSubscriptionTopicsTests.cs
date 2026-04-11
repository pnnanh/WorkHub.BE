using FluentAssertions;
using HotChocolate.Subscriptions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WebApi.GraphQL.Subscriptions;

namespace IntegrationTests.GraphQL;

public class GraphQLSubscriptionTopicsTests
{
    [Fact(DisplayName = "GQL-SUB-01 Task/Notification topics are published with expected naming")]
    public async Task Publisher_ShouldUseExpectedTopics_ForTaskAndNotificationEvents()
    {
        var sender = new RecordingTopicEventSender();

        await using var factory = new TestWebApplicationFactory(
            responseFactory: _ => throw new InvalidOperationException("Request sender not used in this test"),
            configureServices: services =>
            {
                services.RemoveAll<ITopicEventSender>();
                services.AddSingleton<ITopicEventSender>(sender);
            });

        using var scope = factory.Services.CreateScope();
        var publisher = scope.ServiceProvider.GetRequiredService<IGraphQLEventPublisher>();

        var taskId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        await publisher.PublishTaskUpdatedAsync(new TaskUpdatedEvent(taskId, "Task", "InProgress", "High", DateTime.UtcNow, Guid.NewGuid()), TestContext.Current.CancellationToken);
        await publisher.PublishTaskCreatedAsync(new TaskCreatedEvent(taskId, orgId, "Task", "ToDo", DateTime.UtcNow, Guid.NewGuid()), TestContext.Current.CancellationToken);
        await publisher.PublishTaskStatusChangedAsync(new TaskStatusChangedEvent(taskId, "ToDo", "InProgress", DateTime.UtcNow, Guid.NewGuid()), TestContext.Current.CancellationToken);
        await publisher.PublishNotificationAsync(new NotificationReceivedEvent(Guid.NewGuid(), userId, "Info", "Ping", DateTime.UtcNow), TestContext.Current.CancellationToken);

        sender.Topics.Should().Contain($"task-updated-{taskId}");
        sender.Topics.Should().Contain($"task-created-{orgId}");
        sender.Topics.Should().Contain($"task-status-changed-{taskId}");
        sender.Topics.Should().Contain($"notification-{userId}");
    }

    [Fact(DisplayName = "GQL-SUB-02 Chat/User/Meeting topics are published with expected naming")]
    public async Task Publisher_ShouldUseExpectedTopics_ForChatUserAndMeetingEvents()
    {
        var sender = new RecordingTopicEventSender();

        await using var factory = new TestWebApplicationFactory(
            responseFactory: _ => throw new InvalidOperationException("Request sender not used in this test"),
            configureServices: services =>
            {
                services.RemoveAll<ITopicEventSender>();
                services.AddSingleton<ITopicEventSender>(sender);
            });

        using var scope = factory.Services.CreateScope();
        var publisher = scope.ServiceProvider.GetRequiredService<IGraphQLEventPublisher>();

        var roomId = Guid.NewGuid();
        var meetingId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        await publisher.PublishChatMessageAsync(new ChatMessageEvent(Guid.NewGuid(), roomId, Guid.NewGuid(), "Alice", "Hello", DateTime.UtcNow), TestContext.Current.CancellationToken);
        await publisher.PublishUserPresenceAsync(new UserPresenceEvent(userId, "alice", true, DateTime.UtcNow), TestContext.Current.CancellationToken);
        await publisher.PublishMeetingReminderAsync(new MeetingReminderEvent(meetingId, userId, "Planning", DateTime.UtcNow.AddMinutes(30), 30), TestContext.Current.CancellationToken);
        await publisher.PublishMeetingStatusChangedAsync(new MeetingStatusChangedEvent(meetingId, "Scheduled", "InProgress", DateTime.UtcNow), TestContext.Current.CancellationToken);
        await publisher.PublishMeetingCreatedAsync(new MeetingCreatedEvent(meetingId, orgId, "Planning", DateTime.UtcNow, DateTime.UtcNow, Guid.NewGuid()), TestContext.Current.CancellationToken);

        sender.Topics.Should().Contain($"chat-message-{roomId}");
        sender.Topics.Should().Contain("user-presence");
        sender.Topics.Should().Contain($"meeting-reminder-{userId}");
        sender.Topics.Should().Contain($"meeting-status-{meetingId}");
        sender.Topics.Should().Contain($"meeting-created-{orgId}");
    }

    private sealed class RecordingTopicEventSender : ITopicEventSender
    {
        public List<string> Topics { get; } = new();

        public ValueTask SendAsync<TMessage>(string topicName, TMessage message, CancellationToken cancellationToken = default)
        {
            Topics.Add(topicName);
            return ValueTask.CompletedTask;
        }

        public ValueTask CompleteAsync(string topicName)
            => ValueTask.CompletedTask;
    }
}