using Chat.Domain.Aggregates;
using Chat.Domain.Events;
using FluentAssertions;
using SharedKernel.Domain.Enums;

namespace UnitTests.Chat;

public class ChatAdvancedFeaturesTests
{
    [Fact(DisplayName = "CHAT-P2-11 Direct room cannot be deleted")]
    public void Delete_ShouldFail_WhenRoomIsDirect()
    {
        var creatorId = Guid.NewGuid();
        var room = ChatRoom.Create(
            name: null,
            type: ChatRoomType.Direct,
            creatorId: creatorId,
            memberIds: new List<Guid> { creatorId, Guid.NewGuid() },
            organizationId: Guid.NewGuid(),
            utcNow: DateTime.UtcNow).Value;

        var result = room.Delete(creatorId);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ChatRoom.CannotDeleteDirectChat");
    }

    [Fact(DisplayName = "CHAT-P2-11 Only creator can delete room")]
    public void Delete_ShouldFail_WhenRequesterIsNotCreator()
    {
        var creatorId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var room = ChatRoom.Create(
            name: "Core Room",
            type: ChatRoomType.Group,
            creatorId: creatorId,
            memberIds: new List<Guid> { creatorId, memberId },
            organizationId: Guid.NewGuid(),
            utcNow: DateTime.UtcNow).Value;

        var result = room.Delete(memberId);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ChatRoom.NotCreator");
    }

    [Fact(DisplayName = "CHAT-P2-11 Delete room should raise domain event")]
    public void Delete_ShouldRaiseDomainEvent_WhenRequesterIsCreator()
    {
        var creatorId = Guid.NewGuid();
        var room = CreateGroupRoom(creatorId);
        room.ClearDomainEvents();

        var result = room.Delete(creatorId);

        result.IsSuccess.Should().BeTrue();
        var deletedEvent = room.DomainEvents.OfType<ChatRoomDeletedDomainEvent>().Single();
        deletedEvent.DeletedById.Should().Be(creatorId);
    }

    [Fact(DisplayName = "CHAT-P2-12 Mute room should update member state")]
    public void MuteForUser_ShouldSetMuteFlags()
    {
        var creatorId = Guid.NewGuid();
        var mutedUntil = DateTime.UtcNow.AddHours(4);
        var room = CreateGroupRoom(creatorId);

        var result = room.MuteForUser(creatorId, mutedUntil);

        result.IsSuccess.Should().BeTrue();
        room.Members.Single(m => m.UserId == creatorId).IsMuted.Should().BeTrue();
        room.Members.Single(m => m.UserId == creatorId).MutedUntil.Should().Be(mutedUntil);
    }

    [Fact(DisplayName = "CHAT-P2-12 Mute room should reject second mute")]
    public void MuteForUser_ShouldFail_WhenAlreadyMuted()
    {
        var creatorId = Guid.NewGuid();
        var room = CreateGroupRoom(creatorId);
        room.MuteForUser(creatorId, DateTime.UtcNow.AddHours(1));

        var result = room.MuteForUser(creatorId, DateTime.UtcNow.AddHours(2));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ChatRoom.MemberAlreadyMuted");
    }

    [Fact(DisplayName = "CHAT-P2-12 Unmute room should clear member state")]
    public void UnmuteForUser_ShouldClearMuteFlags()
    {
        var creatorId = Guid.NewGuid();
        var room = CreateGroupRoom(creatorId);
        room.MuteForUser(creatorId, DateTime.UtcNow.AddHours(1));

        var result = room.UnmuteForUser(creatorId);

        result.IsSuccess.Should().BeTrue();
        room.Members.Single(m => m.UserId == creatorId).IsMuted.Should().BeFalse();
        room.Members.Single(m => m.UserId == creatorId).MutedUntil.Should().BeNull();
    }

    [Fact(DisplayName = "CHAT-P2-09 Pin message should store pin metadata")]
    public void Pin_ShouldSetPinMetadata()
    {
        var pinnedById = Guid.NewGuid();
        var utcNow = DateTime.UtcNow;
        var message = Message.Create(Guid.NewGuid(), Guid.NewGuid(), "Pinned", utcNow, 1).Value;

        var result = message.Pin(pinnedById, utcNow);

        result.IsSuccess.Should().BeTrue();
        message.IsPinned.Should().BeTrue();
        message.PinnedById.Should().Be(pinnedById);
        message.PinnedAt.Should().Be(utcNow);
    }

    [Fact(DisplayName = "CHAT-P2-09 Unpin message should clear pin metadata")]
    public void Unpin_ShouldClearPinMetadata()
    {
        var message = Message.Create(Guid.NewGuid(), Guid.NewGuid(), "Pinned", DateTime.UtcNow, 1).Value;
        message.Pin(Guid.NewGuid(), DateTime.UtcNow);

        var result = message.Unpin();

        result.IsSuccess.Should().BeTrue();
        message.IsPinned.Should().BeFalse();
        message.PinnedById.Should().BeNull();
        message.PinnedAt.Should().BeNull();
    }

    [Fact(DisplayName = "CHAT-P2-10 Mention parsing should raise mentioned users event")]
    public void RaiseMentionEvents_ShouldAddMentionDomainEvent()
    {
        var mentionedUserIds = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() };
        var message = Message.Create(Guid.NewGuid(), Guid.NewGuid(), "Hello", DateTime.UtcNow, 1).Value;
        message.ClearDomainEvents();

        message.RaiseMentionEvents(mentionedUserIds);

        var mentionedEvent = message.DomainEvents.OfType<UsersMentionedDomainEvent>().Single();
        mentionedEvent.MentionedUserIds.Should().Equal(mentionedUserIds);
    }

    private static ChatRoom CreateGroupRoom(Guid creatorId)
    {
        return ChatRoom.Create(
            name: "Core Room",
            type: ChatRoomType.Group,
            creatorId: creatorId,
            memberIds: new List<Guid> { creatorId, Guid.NewGuid() },
            organizationId: Guid.NewGuid(),
            utcNow: DateTime.UtcNow).Value;
    }
}
