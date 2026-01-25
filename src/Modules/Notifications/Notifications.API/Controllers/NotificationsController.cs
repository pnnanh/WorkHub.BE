using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notifications.API.Requests;
using Notifications.Application.Commands.ClearOldNotifications;
using Notifications.Application.Commands.DeleteNotification;
using Notifications.Application.Commands.MarkAllAsRead;
using Notifications.Application.Commands.MarkAsRead;
using Notifications.Application.Commands.SendNotification;
using Notifications.Application.Commands.UpdateNotificationSettings;
using Notifications.Application.Queries.GetNotificationSettings;
using Notifications.Application.Queries.GetNotificationStatistics;
using Notifications.Application.Queries.GetNotifications;
using Notifications.Application.Queries.GetUnreadCount;
using SharedKernel.Domain.Enums;

namespace Notifications.API.Controllers;

[ApiController]
[Route("api/v1/notifications")]
[Authorize]
public sealed class NotificationsController : ControllerBase
{
    private readonly ISender _sender;

    public NotificationsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost("send")]
    public async Task<IActionResult> SendNotification([FromBody] SendNotificationRequest request, CancellationToken cancellationToken)
    {
        var command = new SendNotificationCommand(
            request.UserId,
            request.Type,
            request.Title,
            request.Message,
            request.Data,
            request.RelatedEntityType,
            request.RelatedEntityId);

        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(result.Error);
    }

    [HttpGet]
    public async Task<IActionResult> GetNotifications(
        [FromQuery] bool onlyUnread = false,
        [FromQuery] int pageSize = 50,
        [FromQuery] int pageNumber = 1,
        CancellationToken cancellationToken = default)
    {
        var query = new GetNotificationsQuery(onlyUnread, pageSize, pageNumber);
        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(result.Error);
    }

    [HttpPut("{id:guid}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken cancellationToken)
    {
        var command = new MarkAsReadCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpPut("read-all")]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
    {
        var command = new MarkAllAsReadCommand();
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteNotification(Guid id, CancellationToken cancellationToken)
    {
        var command = new DeleteNotificationCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken)
    {
        var query = new GetUnreadCountQuery();
        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(result.Error);
    }

    [HttpPut("settings")]
    public async Task<IActionResult> UpdateSettings(
        [FromBody] UpdateNotificationSettingsRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateNotificationSettingsCommand(
            request.UserId,
            request.EmailNotifications,
            request.PushNotifications,
            request.TaskAssignments,
            request.MeetingInvites,
            request.Comments,
            request.Mentions);

        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpGet("statistics")]
        public async Task<IActionResult> GetStatistics(
            [FromQuery] Guid userId,
            CancellationToken cancellationToken)
        {
            var query = new GetNotificationStatisticsQuery(userId);
            var result = await _sender.Send(query, cancellationToken);

            return result.IsSuccess
                ? Ok(result.Value)
                : BadRequest(result.Error);
        }

        [HttpDelete("clear")]
        public async Task<IActionResult> ClearOldNotifications(CancellationToken cancellationToken)
        {
            var command = new ClearOldNotificationsCommand();
            var result = await _sender.Send(command, cancellationToken);

            return result.IsSuccess
                ? Ok(new { deletedCount = result.Value })
                : BadRequest(result.Error);
        }

        [HttpGet("settings/{userId:guid}")]
        public async Task<IActionResult> GetSettings(Guid userId, CancellationToken cancellationToken)
        {
            var query = new GetNotificationSettingsQuery(userId);
            var result = await _sender.Send(query, cancellationToken);

            return result.IsSuccess
                ? Ok(result.Value)
                : BadRequest(result.Error);
        }
    }
