using Chat.Application.Queries.GetRoomMembers;
using Chat.Application.Queries.SearchMessages;
using Chat.Domain.Aggregates;
using Chat.Domain.Repositories;
using FluentAssertions;
using NSubstitute;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;

namespace UnitTests.Chat;

public class ChatQueryUserMappingTests
{
    [Fact(DisplayName = "CHAT-P1-QRY-01 GetRoomMembers should map user name and email")]
    public async Task GetRoomMembers_ShouldMapUserIdentity()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var currentUserId = Guid.NewGuid();
        var memberId = Guid.NewGuid();

        var room = CreateGroupRoom(currentUserId, memberId);

        var roomRepository = Substitute.For<IChatRoomRepository>();
        roomRepository.GetByIdAsync(Arg.Any<ChatRoomId>(), Arg.Any<CancellationToken>())
            .Returns(room);

        var currentUserService = Substitute.For<ICurrentUserService>();
        currentUserService.UserId.Returns(currentUserId);

        var userIdentityIntegrationService = Substitute.For<IUserIdentityIntegrationService>();
        userIdentityIntegrationService.GetByIdAsync(memberId, Arg.Any<CancellationToken>())
            .Returns(new IntegrationUserInfo(memberId, "member@workhub.local", "Mia", "Tran", UserStatus.Active));

        userIdentityIntegrationService.GetByIdAsync(currentUserId, Arg.Any<CancellationToken>())
            .Returns(new IntegrationUserInfo(currentUserId, "current@workhub.local", "Current", "User", UserStatus.Active));

        var handler = new GetRoomMembersQueryHandler(
            roomRepository,
            currentUserService,
            userIdentityIntegrationService);

        var result = await handler.Handle(new GetRoomMembersQuery(room.Id.Value), cancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Contain(x => x.UserId == memberId && x.UserName == "Mia Tran" && x.Email == "member@workhub.local");
        result.Value.Should().Contain(x => x.UserId == currentUserId && x.UserName == "Current User" && x.Email == "current@workhub.local");
    }

    [Fact(DisplayName = "CHAT-P1-QRY-02 SearchMessages should map sender name")]
    public async Task SearchMessages_ShouldMapSenderName()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var currentUserId = Guid.NewGuid();
        var senderId = Guid.NewGuid();

        var room = CreateGroupRoom(currentUserId, senderId);
        var message = Message.Create(room.Id.Value, senderId, "hello world", DateTime.UtcNow, 1).Value;

        var roomRepository = Substitute.For<IChatRoomRepository>();
        roomRepository.GetByIdAsync(Arg.Any<ChatRoomId>(), Arg.Any<CancellationToken>())
            .Returns(room);

        var messageRepository = Substitute.For<IMessageRepository>();
        messageRepository.SearchAsync(room.Id.Value, "hello", 1, 20, Arg.Any<CancellationToken>())
            .Returns((new List<Message> { message }, 1));

        var currentUserService = Substitute.For<ICurrentUserService>();
        currentUserService.UserId.Returns(currentUserId);

        var userIdentityIntegrationService = Substitute.For<IUserIdentityIntegrationService>();
        userIdentityIntegrationService.GetByIdAsync(senderId, Arg.Any<CancellationToken>())
            .Returns(new IntegrationUserInfo(senderId, "sender@workhub.local", "Sora", "Lee", UserStatus.Active));

        var handler = new SearchMessagesQueryHandler(
            roomRepository,
            messageRepository,
            currentUserService,
            userIdentityIntegrationService);

        var result = await handler.Handle(new SearchMessagesQuery(room.Id.Value, "hello", 20, 1), cancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.Messages.Should().ContainSingle();
        result.Value.Messages[0].SenderName.Should().Be("Sora Lee");
    }

    [Fact(DisplayName = "CHAT-P1-QRY-03 SearchMessages should fallback sender name to email")]
    public async Task SearchMessages_ShouldFallbackSenderNameToEmail()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var currentUserId = Guid.NewGuid();
        var senderId = Guid.NewGuid();

        var room = CreateGroupRoom(currentUserId, senderId);
        var message = Message.Create(room.Id.Value, senderId, "fallback", DateTime.UtcNow, 1).Value;

        var roomRepository = Substitute.For<IChatRoomRepository>();
        roomRepository.GetByIdAsync(Arg.Any<ChatRoomId>(), Arg.Any<CancellationToken>())
            .Returns(room);

        var messageRepository = Substitute.For<IMessageRepository>();
        messageRepository.SearchAsync(room.Id.Value, "fallback", 1, 20, Arg.Any<CancellationToken>())
            .Returns((new List<Message> { message }, 1));

        var currentUserService = Substitute.For<ICurrentUserService>();
        currentUserService.UserId.Returns(currentUserId);

        var userIdentityIntegrationService = Substitute.For<IUserIdentityIntegrationService>();
        userIdentityIntegrationService.GetByIdAsync(senderId, Arg.Any<CancellationToken>())
            .Returns(new IntegrationUserInfo(senderId, "fallback@workhub.local", "", "", UserStatus.Active));

        var handler = new SearchMessagesQueryHandler(
            roomRepository,
            messageRepository,
            currentUserService,
            userIdentityIntegrationService);

        var result = await handler.Handle(new SearchMessagesQuery(room.Id.Value, "fallback", 20, 1), cancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.Messages[0].SenderName.Should().Be("fallback@workhub.local");
    }

    private static ChatRoom CreateGroupRoom(Guid creatorId, Guid memberId)
    {
        return ChatRoom.Create(
            name: "Room",
            type: ChatRoomType.Group,
            creatorId: creatorId,
            memberIds: [creatorId, memberId],
            organizationId: Guid.NewGuid(),
            utcNow: DateTime.UtcNow).Value;
    }
}
