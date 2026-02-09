using Chat.API.Requests;
using Chat.Application.Commands.AddRoomMember;
using Chat.Application.Commands.ChangeMemberRole;
using Chat.Application.Commands.CreateRoom;
using Chat.Application.Commands.DeleteMessage;
using Chat.Application.Commands.EditMessage;
using Chat.Application.Commands.LeaveRoom;
using Chat.Application.Commands.MarkAsRead;
using Chat.Application.Commands.ReactToMessage;
using Chat.Application.Commands.RemoveReaction;
using Chat.Application.Commands.RemoveRoomMember;
using Chat.Application.Commands.SendMessage;
using Chat.Application.Commands.TransferRoomCreator;
using Chat.Application.Commands.UpdateRoom;
using Chat.Application.Queries.GetHistory;
using Chat.Application.Queries.GetRoomMembers;
using Chat.Application.Queries.GetRooms;
using Chat.Application.Queries.SearchMessages;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedKernel.Domain.Enums;

namespace Chat.API.Controllers;

[ApiController]
[Route("api/v1/chat")]
[Authorize]
public sealed class ChatController : ControllerBase
{
    private readonly ISender _sender;

    public ChatController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost("rooms")]
    public async Task<IActionResult> CreateRoom([FromBody] CreateRoomRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateRoomCommand(
            request.Name,
            request.Type,
            request.MemberIds);

        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetRooms), new { id = result.Value }, result.Value)
            : BadRequest(result.Error);
    }

    [HttpPost("rooms/{roomId:guid}/messages")]
    public async Task<IActionResult> SendMessage(Guid roomId, [FromBody] SendMessageRequest request, CancellationToken cancellationToken)
    {
        var command = new SendMessageCommand(
            roomId,
            request.Content,
            request.AttachmentUrls);

        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(result.Error);
    }

    [HttpPut("messages/{id:guid}")]
    public async Task<IActionResult> EditMessage(Guid id, [FromBody] EditMessageRequest request, CancellationToken cancellationToken)
    {
        var command = new EditMessageCommand(id, request.NewContent);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpDelete("messages/{id:guid}")]
    public async Task<IActionResult> DeleteMessage(Guid id, CancellationToken cancellationToken)
    {
        var command = new DeleteMessageCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpPost("messages/{id:guid}/react")]
    public async Task<IActionResult> ReactToMessage(Guid id, [FromBody] ReactToMessageRequest request, CancellationToken cancellationToken)
    {
        var command = new ReactToMessageCommand(id, request.Reaction);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpDelete("messages/{id:guid}/react")]
    public async Task<IActionResult> RemoveReaction(Guid id, CancellationToken cancellationToken)
    {
        var command = new RemoveReactionCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpGet("rooms/{roomId:guid}/messages")]
    public async Task<IActionResult> GetHistory(
        Guid roomId,
        [FromQuery] int pageSize = 50,
        [FromQuery] Guid? beforeMessageId = null,
        CancellationToken cancellationToken = default)
    {
        var query = new GetHistoryQuery(roomId, pageSize, beforeMessageId);
        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(result.Error);
    }

    [HttpGet("rooms")]
    public async Task<IActionResult> GetRooms(CancellationToken cancellationToken)
    {
        var query = new GetRoomsQuery();
        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(result.Error);
    }

    [HttpPost("rooms/{roomId:guid}/members")]
    public async Task<IActionResult> AddRoomMember(Guid roomId, [FromBody] AddRoomMemberRequest request, CancellationToken cancellationToken)
    {
        var command = new AddRoomMemberCommand(roomId, request.UserId);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpDelete("rooms/{roomId:guid}/members/{userId:guid}")]
    public async Task<IActionResult> RemoveRoomMember(Guid roomId, Guid userId, CancellationToken cancellationToken)
    {
        var command = new RemoveRoomMemberCommand(roomId, userId);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpPost("rooms/{roomId:guid}/leave")]
    public async Task<IActionResult> LeaveRoom(Guid roomId, CancellationToken cancellationToken)
    {
        var command = new LeaveRoomCommand(roomId);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpPut("rooms/{roomId:guid}/read")]
        public async Task<IActionResult> MarkAsRead(Guid roomId, [FromBody] MarkAsReadRequest request, CancellationToken cancellationToken)
        {
            var command = new MarkAsReadCommand(roomId, request.LastReadMessageId);
            var result = await _sender.Send(command, cancellationToken);

            return result.IsSuccess
                ? NoContent()
                : BadRequest(result.Error);
        }

        [HttpGet("rooms/{roomId:guid}/search")]
        public async Task<IActionResult> SearchMessages(
            Guid roomId,
            [FromQuery] string searchTerm,
            [FromQuery] int pageSize = 50,
            [FromQuery] int pageNumber = 1,
            CancellationToken cancellationToken = default)
        {
            var query = new SearchMessagesQuery(roomId, searchTerm, pageSize, pageNumber);
            var result = await _sender.Send(query, cancellationToken);

            return result.IsSuccess
                ? Ok(result.Value)
                : BadRequest(result.Error);
        }

        [HttpGet("rooms/{roomId:guid}/members")]
        public async Task<IActionResult> GetRoomMembers(Guid roomId, CancellationToken cancellationToken)
        {
            var query = new GetRoomMembersQuery(roomId);
            var result = await _sender.Send(query, cancellationToken);

            return result.IsSuccess
                ? Ok(result.Value)
                : BadRequest(result.Error);
        }

        [HttpPut("rooms/{roomId:guid}")]
        public async Task<IActionResult> UpdateRoom(Guid roomId, [FromBody] UpdateRoomRequest request, CancellationToken cancellationToken)
        {
            var command = new UpdateRoomCommand(roomId, request.Name);
            var result = await _sender.Send(command, cancellationToken);

            return result.IsSuccess
                ? NoContent()
                : BadRequest(result.Error);
        }

        [HttpPut("rooms/{roomId:guid}/transfer-creator")]
        public async Task<IActionResult> TransferCreator(Guid roomId, [FromBody] TransferCreatorRequest request, CancellationToken cancellationToken)
        {
            var command = new TransferRoomCreatorCommand(roomId, request.NewCreatorId);
            var result = await _sender.Send(command, cancellationToken);

            return result.IsSuccess
                ? NoContent()
                : BadRequest(result.Error);
        }

        [HttpPut("rooms/{roomId:guid}/members/{userId:guid}/role")]
        public async Task<IActionResult> ChangeMemberRole(
            Guid roomId,
            Guid userId,
            [FromBody] ChangeMemberRoleRequest request,
            CancellationToken cancellationToken)
        {
            var command = new ChangeMemberRoleCommand(roomId, userId, request.NewRole);
            var result = await _sender.Send(command, cancellationToken);

            return result.IsSuccess
                ? NoContent()
                : BadRequest(result.Error);
        }
    }
