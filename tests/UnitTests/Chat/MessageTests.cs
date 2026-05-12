using Chat.Domain.Aggregates;
using FluentAssertions;
using SharedKernel.Domain.Enums;
using System.Reflection;

namespace UnitTests.Chat;

public class MessageTests
{
    [Fact(DisplayName = "CHAT-P0-03 Message creation requires valid content")]
    public void Create_ShouldFail_WhenContentIsEmpty()
    {
        var result = Message.Create(Guid.NewGuid(), Guid.NewGuid(), string.Empty, DateTime.UtcNow, 1);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Message.Content.Empty");
    }

    [Fact(DisplayName = "CHAT-P0-04 Message edit by sender should succeed in allowed window")]
    public void Edit_ShouldSucceed_WhenMessageNotExpired()
    {
        var message = Message.Create(Guid.NewGuid(), Guid.NewGuid(), "Initial", DateTime.UtcNow, 1).Value;

        var result = message.Edit("Updated", DateTime.UtcNow);

        result.IsSuccess.Should().BeTrue();
        message.Content.Value.Should().Be("Updated");
        message.EditedAt.Should().NotBeNull();
    }

    [Fact(DisplayName = "CHAT-P0-04 Message edit should fail after 1 hour")]
    public void Edit_ShouldFail_WhenMessageIsExpired()
    {
        var message = Message.Create(Guid.NewGuid(), Guid.NewGuid(), "Initial", DateTime.UtcNow, 1).Value;
        SetSentAt(message, DateTime.UtcNow.AddHours(-2));

        var result = message.Edit("Updated", DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Message.EditTimeExpired");
    }

    [Fact(DisplayName = "CHAT-P0-05 Message delete should soft-delete message")]
    public void DeleteMessage_ShouldSetDeletedFlag_WhenWithinAllowedWindow()
    {
        var message = Message.Create(Guid.NewGuid(), Guid.NewGuid(), "Message", DateTime.UtcNow, 1).Value;

        var result = message.DeleteMessage(DateTime.UtcNow);

        result.IsSuccess.Should().BeTrue();
        message.IsDeleted.Should().BeTrue();
    }

    [Fact(DisplayName = "CHAT-P0-05 Message delete should fail after 24 hours")]
    public void DeleteMessage_ShouldFail_WhenMessageIsExpired()
    {
        var message = Message.Create(Guid.NewGuid(), Guid.NewGuid(), "Message", DateTime.UtcNow, 1).Value;
        SetSentAt(message, DateTime.UtcNow.AddHours(-25));

        var result = message.DeleteMessage(DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Message.DeleteTimeExpired");
    }

    [Fact(DisplayName = "CHAT-P1-01 Reaction toggle should keep one reaction per user")]
    public void AddReaction_ShouldReplaceExistingReaction_ForSameUser()
    {
        var userId = Guid.NewGuid();
        var message = Message.Create(Guid.NewGuid(), Guid.NewGuid(), "Message", DateTime.UtcNow, 1).Value;
        message.AddReaction(userId, Reaction.Heart, DateTime.UtcNow);

        var result = message.AddReaction(userId, Reaction.Surprised, DateTime.UtcNow);

        result.IsSuccess.Should().BeTrue();
        message.Reactions.Should().HaveCount(1);
        message.Reactions.Single().Reaction.Should().Be(Reaction.Surprised);
    }

    [Fact(DisplayName = "CHAT-P0-05 Cannot react to deleted message")]
    public void AddReaction_ShouldFail_WhenMessageDeleted()
    {
        var message = Message.Create(Guid.NewGuid(), Guid.NewGuid(), "Message", DateTime.UtcNow, 1).Value;
        message.DeleteMessage(DateTime.UtcNow);

        var result = message.AddReaction(Guid.NewGuid(), Reaction.Heart, DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Message.CannotReactToDeleted");
    }

    private static void SetSentAt(Message message, DateTime value)
    {
        var property = typeof(Message).GetProperty(nameof(Message.SentAt), BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        property.Should().NotBeNull();
        property!.SetValue(message, value);
    }
}
