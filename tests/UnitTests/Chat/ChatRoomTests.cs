using Chat.Domain.Aggregates;
using FluentAssertions;
using SharedKernel.Domain.Enums;

namespace UnitTests.Chat;

public class ChatRoomTests
{
    [Fact(DisplayName = "CHAT-P0-01 Direct room requires exactly 2 members")]
    public void Create_ShouldFail_WhenDirectRoomDoesNotHaveTwoMembers()
    {
        var creatorId = Guid.NewGuid();

        var result = ChatRoom.Create(
            name: null,
            type: ChatRoomType.Direct,
            creatorId: creatorId,
            memberIds: new List<Guid> { creatorId },
            organizationId: Guid.NewGuid(),
            utcNow: DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ChatRoom.DirectRoomMembers");
    }

    [Fact(DisplayName = "CHAT-P0-02 Group room requires name")]
    public void Create_ShouldFail_WhenGroupRoomNameIsMissing()
    {
        var creatorId = Guid.NewGuid();

        var result = ChatRoom.Create(
            name: null,
            type: ChatRoomType.Group,
            creatorId: creatorId,
            memberIds: new List<Guid> { creatorId, Guid.NewGuid() },
            organizationId: Guid.NewGuid(),
            utcNow: DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ChatRoom.GroupNameRequired");
    }

    [Fact(DisplayName = "CHAT-P0-03 Non-member cannot pass add-member permission check")]
    public void CanAddMember_ShouldFail_WhenRequesterNotMember()
    {
        var creatorId = Guid.NewGuid();
        var room = CreateGroupRoom(creatorId);

        var result = room.CanAddMember(Guid.NewGuid());

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ChatRoom.NotMember");
    }

    [Fact(DisplayName = "CHAT-P0-03 Regular member cannot pass remove-member permission check")]
    public void CanRemoveMember_ShouldFail_WhenRequesterIsRegularMember()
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

        var result = room.CanRemoveMember(memberId);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ChatRoom.InsufficientPermission");
    }

    [Fact(DisplayName = "CHAT-P0-06 Cannot remove creator from room")]
    public void RemoveMember_ShouldFail_WhenRemovingCreator()
    {
        var creatorId = Guid.NewGuid();
        var room = CreateGroupRoom(creatorId);

        var result = room.RemoveMember(creatorId);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ChatRoom.CannotRemoveCreator");
    }

    [Fact(DisplayName = "CHAT-P0-07 Creator transfer requires target to be existing member")]
    public void TransferCreator_ShouldFail_WhenTargetNotMember()
    {
        var creatorId = Guid.NewGuid();
        var room = CreateGroupRoom(creatorId);

        var result = room.TransferCreator(creatorId, Guid.NewGuid());

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ChatRoom.NewCreatorNotMember");
    }

    [Fact(DisplayName = "CHAT-P0-07 Creator transfer should update creator id")]
    public void TransferCreator_ShouldSucceed_WhenTargetIsMember()
    {
        var creatorId = Guid.NewGuid();
        var newCreatorId = Guid.NewGuid();
        var room = ChatRoom.Create(
            name: "Core Room",
            type: ChatRoomType.Group,
            creatorId: creatorId,
            memberIds: new List<Guid> { creatorId, newCreatorId },
            organizationId: Guid.NewGuid(),
            utcNow: DateTime.UtcNow).Value;

        var result = room.TransferCreator(creatorId, newCreatorId);

        result.IsSuccess.Should().BeTrue();
        room.CreatorId.Should().Be(newCreatorId);
    }

    [Fact(DisplayName = "CHAT-P0-08 Creator cannot leave room before transfer")]
    public void Leave_ShouldFail_WhenUserIsCreator()
    {
        var creatorId = Guid.NewGuid();
        var room = CreateGroupRoom(creatorId);

        var result = room.Leave(creatorId);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ChatRoom.CreatorCannotLeave");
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
