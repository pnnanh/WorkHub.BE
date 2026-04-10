using BuildingBlocks.Results;
using Chat.Application.Commands.DeleteRoom;
using Chat.Application.Commands.MuteRoom;
using Chat.Application.Commands.PinMessage;
using Chat.Application.Queries.GetHistory;
using Chat.Application.Queries.GetPinnedMessages;
using FluentAssertions;
using IntegrationTests.Testing;
using System.Net;

namespace IntegrationTests.Chat;

public class ChatAdvancedEndpointsTests
{
    [Fact(DisplayName = "CHAT-INT-01 Pin endpoint dispatches command and returns no content")]
    public async Task PinMessage_ShouldReturnNoContent()
    {
        var messageId = Guid.NewGuid();
        var invoked = false;

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            PinMessageCommand command when command.MessageId == messageId => MarkInvoked(),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.PostAsyncCt($"/api/v1/chat/messages/{messageId}/pin", content: null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        invoked.Should().BeTrue();

        Result MarkInvoked()
        {
            invoked = true;
            return Result.Success();
        }
    }

    [Fact(DisplayName = "CHAT-INT-02 Get pinned messages returns ok")]
    public async Task GetPinnedMessages_ShouldReturnOk()
    {
        var roomId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            GetPinnedMessagesQuery query when query.RoomId == roomId => Result<List<MessageDto>>.Success(new List<MessageDto>()),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.GetAsyncCt($"/api/v1/chat/rooms/{roomId}/pinned");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "CHAT-INT-03 Delete room dispatches command and returns no content")]
    public async Task DeleteRoom_ShouldReturnNoContent()
    {
        var roomId = Guid.NewGuid();
        var invoked = false;

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            DeleteRoomCommand command when command.RoomId == roomId => MarkInvoked(),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.DeleteAsyncCt($"/api/v1/chat/rooms/{roomId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        invoked.Should().BeTrue();

        Result MarkInvoked()
        {
            invoked = true;
            return Result.Success();
        }
    }

    [Fact(DisplayName = "CHAT-INT-04 Mute room dispatches command and returns no content")]
    public async Task MuteRoom_ShouldReturnNoContent()
    {
        var roomId = Guid.NewGuid();
        var mutedUntil = DateTime.UtcNow.AddHours(2);
        var invoked = false;

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            MuteRoomCommand command when command.RoomId == roomId && command.MutedUntil == mutedUntil => MarkInvoked(),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsyncCt($"/api/v1/chat/rooms/{roomId}/mute", new { mutedUntil });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        invoked.Should().BeTrue();

        Result MarkInvoked()
        {
            invoked = true;
            return Result.Success();
        }
    }
}
