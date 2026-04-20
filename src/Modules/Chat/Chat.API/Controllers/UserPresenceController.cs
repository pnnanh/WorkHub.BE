using SharedKernel.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Chat.API.Responses;
using SharedKernel.Domain.Enums;

namespace Chat.API.Controllers;

[ApiController]
[Route("api/v1/users/presence")]
[Authorize]
public class UserPresenceController : ControllerBase
{
    private readonly IConnectionTracker _connectionTracker;
    private readonly IUserPresenceService _userPresenceService;
    private readonly ICurrentUserService _currentUserService;

    public UserPresenceController(
        IConnectionTracker connectionTracker,
        IUserPresenceService userPresenceService,
        ICurrentUserService currentUserService)
    {
        _connectionTracker = connectionTracker;
        _userPresenceService = userPresenceService;
        _currentUserService = currentUserService;
    }

    /// <summary>
    /// Get online status for a specific user
    /// </summary>
    [HttpGet("{userId}")]
    public async Task<IActionResult> GetUserPresence(Guid userId)
    {
        var isOnline = await _connectionTracker.IsUserOnlineAsync(userId.ToString());
        var connections = await _connectionTracker.GetConnectionsAsync(userId.ToString());
        var status = await _userPresenceService.GetStatusAsync(userId.ToString());

        return Ok(new UserPresenceDto(
            userId,
            isOnline,
            status,
            connections.Count,
            DateTime.UtcNow));
    }

    /// <summary>
    /// Get online status for multiple users (bulk check)
    /// </summary>
    [HttpPost("bulk")]
    public async Task<IActionResult> GetBulkPresence([FromBody] List<Guid> userIds)
    {
        var statuses = await _connectionTracker.GetOnlineStatusesAsync(userIds.Select(static id => id.ToString()));
        var presenceStatuses = await _userPresenceService.GetStatusesAsync(userIds.Select(static id => id.ToString()));
        var result = userIds.Select(userId => new BulkUserPresenceDto(
            userId,
            statuses.TryGetValue(userId.ToString(), out var isOnline) && isOnline,
            presenceStatuses.TryGetValue(userId.ToString(), out var presenceStatus)
                ? presenceStatus
                : UserPresenceStatus.Offline));

        return Ok(result);
    }

    /// <summary>
    /// Update the current user's presence status (Online, Idle, DoNotDisturb)
    /// </summary>
    [HttpPut("status")]
    public async Task<IActionResult> SetPresenceStatus([FromBody] SetPresenceStatusRequest request)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Unauthorized();

        await _userPresenceService.SetStatusAsync(currentUserId.ToString(), request.Status);
        return NoContent();
    }

    /// <summary>
    /// Get all online users count
    /// </summary>
    [HttpGet("online/count")]
    public async Task<IActionResult> GetOnlineCount()
    {
        var counts = await _connectionTracker.GetOnlineUsersCountAsync();
        return Ok(counts);
    }

    /// <summary>
    /// Get all online user IDs
    /// </summary>
    [HttpGet("online/users")]
    public async Task<IActionResult> GetOnlineUsers()
    {
        var userIds = await _connectionTracker.GetAllOnlineUserIdsAsync();
        return Ok(new OnlineUsersDto(
            userIds.Count,
            userIds,
            DateTime.UtcNow));
    }
}
