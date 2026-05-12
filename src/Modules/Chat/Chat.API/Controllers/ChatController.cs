using BuildingBlocks.Api;
using BuildingBlocks.Results;
using Chat.API.Requests;
using Chat.Application.Commands.AddRoomMember;
using Chat.Application.Commands.ChangeMemberRole;
using Chat.Application.Commands.CreateRoom;
using Chat.Application.Commands.DeleteMessage;
using Chat.Application.Commands.EditMessage;
using Chat.Application.Commands.LeaveRoom;
using Chat.Application.Commands.MarkAsRead;
using Chat.Application.Commands.PinMessage;
using Chat.Application.Commands.UnpinMessage;
using Chat.Application.Commands.DeleteRoom;
using Chat.Application.Commands.MuteRoom;
using Chat.Application.Commands.UnmuteRoom;
using Chat.Application.Commands.ReactToMessage;
using Chat.Application.Commands.RemoveReaction;
using Chat.Application.Commands.RemoveRoomMember;
using Chat.Application.Commands.SendMessage;
using Chat.Application.Commands.TransferRoomCreator;
using Chat.Application.Commands.UpdateRoom;
using Chat.Application.Queries.GetHistory;
using Chat.Application.Queries.GetRoom;
using Chat.Application.Queries.GetRoomMembers;
using Chat.Application.Queries.GetRooms;
using Chat.Application.Queries.SearchMessages;
using Chat.Application.Queries.GetThreadReplies;
using Chat.Application.Queries.GetPinnedMessages;
using BuildingBlocks.Cqrs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedKernel.Authorization;
using SharedKernel.Domain.Enums;

namespace Chat.API.Controllers;

[ApiController]
[Route("api/v1/chat")]
[Authorize]
public sealed class ChatController : ControllerBase
{
    private readonly IRequestSender _sender;

    public ChatController(IRequestSender sender)
    {
        _sender = sender;
    }

    [HttpPost("rooms")]
    [Authorize(Policy = Permissions.ChatManageRooms)]
    public async Task<IActionResult> CreateRoom([FromBody] CreateRoomRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateRoomCommand(
            request.Name,
            request.Type,
            request.MemberIds);

        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(value => CreatedAtAction(nameof(GetRooms), new { id = value }, value));
    }

    [HttpPost("rooms/{roomId:guid}/messages")]
    [Authorize(Policy = Permissions.ChatSend)]
    public async Task<IActionResult> SendMessage(Guid roomId, [FromBody] SendMessageRequest request, CancellationToken cancellationToken)
    {
        var command = new SendMessageCommand(
            roomId,
            request.Content,
            request.AttachmentUrls,
            request.ParentMessageId);

        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(value => Ok(value));
    }

    [HttpPut("messages/{id:guid}")]
    [Authorize(Policy = Permissions.ChatSend)]
    public async Task<IActionResult> EditMessage(Guid id, [FromBody] EditMessageRequest request, CancellationToken cancellationToken)
    {
        var command = new EditMessageCommand(id, request.NewContent);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpDelete("messages/{id:guid}")]
    [Authorize(Policy = Permissions.ChatSend)]
    public async Task<IActionResult> DeleteMessage(Guid id, CancellationToken cancellationToken)
    {
        var command = new DeleteMessageCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPost("messages/{id:guid}/react")]
    [Authorize(Policy = Permissions.ChatSend)]
    public async Task<IActionResult> ReactToMessage(Guid id, [FromBody] ReactToMessageRequest request, CancellationToken cancellationToken)
    {
        var command = new ReactToMessageCommand(id, request.Reaction);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpDelete("messages/{id:guid}/react")]
    [Authorize(Policy = Permissions.ChatSend)]
    public async Task<IActionResult> RemoveReaction(Guid id, CancellationToken cancellationToken)
    {
        var command = new RemoveReactionCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpGet("rooms/{roomId:guid}/messages")]
    [Authorize(Policy = Permissions.ChatRead)]
    public async Task<IActionResult> GetHistory(
        Guid roomId,
        [FromQuery] int pageSize = 50,
        [FromQuery] Guid? beforeMessageId = null,
        CancellationToken cancellationToken = default)
    {
        var query = new GetHistoryQuery(roomId, pageSize, beforeMessageId);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpGet("rooms/{roomId:guid}/messages/{parentMessageId:guid}/replies")]
    [Authorize(Policy = Permissions.ChatRead)]
    public async Task<IActionResult> GetThreadReplies(
        Guid roomId,
        Guid parentMessageId,
        [FromQuery] int pageSize = 50,
        [FromQuery] Guid? beforeMessageId = null,
        CancellationToken cancellationToken = default)
    {
        var query = new GetThreadRepliesQuery(roomId, parentMessageId, pageSize, beforeMessageId);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpGet("rooms")]
    [Authorize(Policy = Permissions.ChatRead)]
    public async Task<IActionResult> GetRooms(CancellationToken cancellationToken)
    {
        var query = new GetRoomsQuery();
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpGet("rooms/{roomId:guid}")]
    [Authorize(Policy = Permissions.ChatRead)]
    public async Task<IActionResult> GetRoom(Guid roomId, CancellationToken cancellationToken)
    {
        var query = new GetRoomQuery(roomId);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpPost("rooms/{roomId:guid}/members")]
    [Authorize(Policy = Permissions.ChatManageRooms)]
    public async Task<IActionResult> AddRoomMember(Guid roomId, [FromBody] AddRoomMemberRequest request, CancellationToken cancellationToken)
    {
        var command = new AddRoomMemberCommand(roomId, request.UserId);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpDelete("rooms/{roomId:guid}/members/{userId:guid}")]
    [Authorize(Policy = Permissions.ChatManageRooms)]
    public async Task<IActionResult> RemoveRoomMember(Guid roomId, Guid userId, CancellationToken cancellationToken)
    {
        var command = new RemoveRoomMemberCommand(roomId, userId);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPost("rooms/{roomId:guid}/leave")]
    [Authorize(Policy = Permissions.ChatSend)]
    public async Task<IActionResult> LeaveRoom(Guid roomId, CancellationToken cancellationToken)
    {
        var command = new LeaveRoomCommand(roomId);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPut("rooms/{roomId:guid}/read")]
    [Authorize(Policy = Permissions.ChatSend)]
        public async Task<IActionResult> MarkAsRead(Guid roomId, [FromBody] MarkAsReadRequest request, CancellationToken cancellationToken)
        {
            var command = new MarkAsReadCommand(roomId, request.LastReadMessageId);
            var result = await _sender.Send(command, cancellationToken);

            return result.ToActionResult(NoContent());
        }

        [HttpGet("rooms/{roomId:guid}/search")]
        [Authorize(Policy = Permissions.ChatRead)]
        public async Task<IActionResult> SearchMessages(
            Guid roomId,
            [FromQuery] string searchTerm,
            [FromQuery] int pageSize = 50,
            [FromQuery] int pageNumber = 1,
            CancellationToken cancellationToken = default)
        {
            var query = new SearchMessagesQuery(roomId, searchTerm, pageSize, pageNumber);
            var result = await _sender.Send(query, cancellationToken);

            return result.ToActionResult(Ok);
        }

        [HttpGet("rooms/{roomId:guid}/members")]
        [Authorize(Policy = Permissions.ChatRead)]
        public async Task<IActionResult> GetRoomMembers(Guid roomId, CancellationToken cancellationToken)
        {
            var query = new GetRoomMembersQuery(roomId);
            var result = await _sender.Send(query, cancellationToken);

            return result.ToActionResult(Ok);
        }

        [HttpPut("rooms/{roomId:guid}")]
        [Authorize(Policy = Permissions.ChatManageRooms)]
        public async Task<IActionResult> UpdateRoom(Guid roomId, [FromBody] UpdateRoomRequest request, CancellationToken cancellationToken)
        {
            var command = new UpdateRoomCommand(roomId, request.Name);
            var result = await _sender.Send(command, cancellationToken);

            return result.ToActionResult(NoContent());
        }

        [HttpPut("rooms/{roomId:guid}/transfer-creator")]
        [Authorize(Policy = Permissions.ChatManageRooms)]
        public async Task<IActionResult> TransferCreator(Guid roomId, [FromBody] TransferCreatorRequest request, CancellationToken cancellationToken)
        {
            var command = new TransferRoomCreatorCommand(roomId, request.NewCreatorId);
            var result = await _sender.Send(command, cancellationToken);

            return result.ToActionResult(NoContent());
        }

        [HttpPut("rooms/{roomId:guid}/members/{userId:guid}/role")]
        [Authorize(Policy = Permissions.ChatManageRooms)]
        public async Task<IActionResult> ChangeMemberRole(
            Guid roomId,
            Guid userId,
            [FromBody] ChangeMemberRoleRequest request,
            CancellationToken cancellationToken)
        {
            var command = new ChangeMemberRoleCommand(roomId, userId, request.NewRole);
            var result = await _sender.Send(command, cancellationToken);

            return result.ToActionResult(NoContent());
        }

        [HttpPost("messages/{id:guid}/pin")]
        [Authorize(Policy = Permissions.ChatSend)]
        public async Task<IActionResult> PinMessage(Guid id, CancellationToken cancellationToken)
        {
            var command = new PinMessageCommand(id);
            var result = await _sender.Send(command, cancellationToken);

            return result.ToActionResult(NoContent());
        }

        [HttpDelete("messages/{id:guid}/pin")]
        [Authorize(Policy = Permissions.ChatSend)]
        public async Task<IActionResult> UnpinMessage(Guid id, CancellationToken cancellationToken)
        {
            var command = new UnpinMessageCommand(id);
            var result = await _sender.Send(command, cancellationToken);

            return result.ToActionResult(NoContent());
        }

        [HttpGet("rooms/{roomId:guid}/pinned")]
        [Authorize(Policy = Permissions.ChatRead)]
        public async Task<IActionResult> GetPinnedMessages(Guid roomId, CancellationToken cancellationToken)
        {
            var query = new GetPinnedMessagesQuery(roomId);
            var result = await _sender.Send(query, cancellationToken);

            return result.ToActionResult(Ok);
        }

    [HttpDelete("rooms/{roomId:guid}")]
    [Authorize(Policy = Permissions.ChatManageRooms)]
    public async Task<IActionResult> DeleteRoom(Guid roomId, CancellationToken cancellationToken)
    {
        var command = new DeleteRoomCommand(roomId);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPost("rooms/{roomId:guid}/mute")]
    [Authorize(Policy = Permissions.ChatSend)]
    public async Task<IActionResult> MuteRoom(Guid roomId, [FromBody] MuteRoomRequest request, CancellationToken cancellationToken)
    {
        var command = new MuteRoomCommand(roomId, request.MutedUntil);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpDelete("rooms/{roomId:guid}/mute")]
    [Authorize(Policy = Permissions.ChatSend)]
    public async Task<IActionResult> UnmuteRoom(Guid roomId, CancellationToken cancellationToken)
    {
        var command = new UnmuteRoomCommand(roomId);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }
}
