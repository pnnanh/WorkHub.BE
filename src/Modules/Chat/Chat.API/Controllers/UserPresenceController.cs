using Infrastructure.Realtime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chat.API.Controllers;

[ApiController]
[Route("api/users/presence")]
[Authorize]
public class UserPresenceController : ControllerBase
{
    private readonly IConnectionTracker _connectionTracker;

    public UserPresenceController(IConnectionTracker connectionTracker)
    {
        _connectionTracker = connectionTracker;
    }

    /// <summary>
    /// Get online status for a specific user
    /// </summary>
    [HttpGet("{userId}")]
    public async Task<IActionResult> GetUserPresence(Guid userId)
    {
        var isOnline = await _connectionTracker.IsUserOnlineAsync(userId.ToString());
        var connections = await _connectionTracker.GetConnectionsAsync(userId.ToString());

        return Ok(new
        {
            UserId = userId,
            IsOnline = isOnline,
            ConnectionCount = connections.Count,
            LastChecked = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Get online status for multiple users (bulk check)
    /// </summary>
    [HttpPost("bulk")]
    public async Task<IActionResult> GetBulkPresence([FromBody] List<Guid> userIds)
    {
        var result = new List<object>();

        foreach (var userId in userIds)
        {
            var isOnline = await _connectionTracker.IsUserOnlineAsync(userId.ToString());
            result.Add(new
            {
                UserId = userId,
                IsOnline = isOnline
            });
        }

        return Ok(result);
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
        return Ok(new
        {
            Count = userIds.Count,
            UserIds = userIds,
            Timestamp = DateTime.UtcNow
        });
    }
}
