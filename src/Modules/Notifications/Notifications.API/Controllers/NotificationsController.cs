using BuildingBlocks.Api;
using BuildingBlocks.Results;
using BuildingBlocks.Cqrs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notifications.Application.Commands.ClearOldNotifications;
using Notifications.Application.Commands.DeleteNotification;
using Notifications.Application.Commands.MarkAllAsRead;
using Notifications.Application.Commands.MarkAsRead;
using Notifications.Application.Commands.UpdateNotificationSettings;
using Notifications.Application.Queries.GetNotificationSettings;
using Notifications.Application.Queries.GetNotificationStatistics;
using Notifications.Application.Queries.GetNotifications;
using Notifications.Application.Queries.GetUnreadCount;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;
using Notifications.API.Responses;

namespace Notifications.API.Controllers;

[ApiController]
[Route("api/v1/notifications")]
[Authorize]
public sealed class NotificationsController : ControllerBase
{
    private readonly IRequestSender _sender;
    private readonly ICurrentUserService _currentUserService;

    public NotificationsController(IRequestSender sender, ICurrentUserService currentUserService)
    {
        _sender = sender;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    public async Task<IActionResult> GetNotifications(
        [FromQuery] bool onlyUnread = false,
        [FromQuery] NotificationType? type = null,
        [FromQuery] int pageSize = 50,
        [FromQuery] int pageNumber = 1,
        CancellationToken cancellationToken = default)
    {
        var query = new GetNotificationsQuery(onlyUnread, type, pageSize, pageNumber);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpPut("{id:guid}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken cancellationToken)
    {
        var command = new MarkAsReadCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPut("read-all")]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
    {
        var command = new MarkAllAsReadCommand();
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteNotification(Guid id, CancellationToken cancellationToken)
    {
        var command = new DeleteNotificationCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Unauthorized();

        var query = new GetUnreadCountQuery(currentUserId);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(value => Ok(value));
    }

    [HttpPut("settings")]
    public async Task<IActionResult> UpdateSettings(
        [FromBody] Requests.UpdateNotificationSettingsRequest request,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;
        var targetUserId = request.UserId ?? currentUserId;

        if (targetUserId is not { } userId)
            return Unauthorized();

        if (userId != currentUserId)
            return Forbid();

        var command = new UpdateNotificationSettingsCommand(
            userId,
            request.EmailNotifications,
            request.PushNotifications,
            request.TaskAssignments,
            request.MeetingInvites,
            request.Comments,
            request.Mentions);

        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpGet("statistics")]
    public async Task<IActionResult> GetStatistics([FromQuery] Guid? userId, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;
        var targetUserId = userId ?? currentUserId;

        if (targetUserId is not { } resolvedUserId)
            return Unauthorized();

        var query = new GetNotificationStatisticsQuery(resolvedUserId);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpDelete("clear")]
    public async Task<IActionResult> ClearOldNotifications(CancellationToken cancellationToken)
    {
        var command = new ClearOldNotificationsCommand();
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(value => Ok(new NotificationDeleteCountResponse(value)));
    }

    [HttpGet("settings")]
    public async Task<IActionResult> GetSettings([FromQuery] Guid? userId, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;
        var targetUserId = userId ?? currentUserId;

        if (targetUserId is not { } resolvedUserId)
            return Unauthorized();

        var query = new GetNotificationSettingsQuery(resolvedUserId);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpGet("settings/{userId:guid}")]
    public async Task<IActionResult> GetSettingsByUserId(Guid userId, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;
        if (currentUserId != userId)
            return Forbid();

        var query = new GetNotificationSettingsQuery(userId);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }
}

