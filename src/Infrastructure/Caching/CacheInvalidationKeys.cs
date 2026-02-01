using SharedKernel.Caching;

namespace Infrastructure.Caching;

/// <summary>
/// Cache invalidation helpers for Infrastructure layer.
/// Uses SharedKernel.Caching.CacheKeys for key generation.
/// </summary>
public static class CacheInvalidationKeys
{
    /// <summary>Get all cache keys for a user (for bulk invalidation)</summary>
    public static string[] GetUserKeys(Guid userId) =>
    [
        CacheKeys.UserProfile(userId),
        CacheKeys.UserPreferences(userId),
        CacheKeys.NotificationSettings(userId),
        $"user:{userId}:*", // Wildcard for all user-related keys
        $"chat:user:{userId}:*",
        $"notification:*:user{userId}*",
        $"calendar:user{userId}:*"
    ];

    /// <summary>Get all cache keys for an organization</summary>
    public static string[] GetOrganizationKeys(Guid orgId) =>
    [
        CacheKeys.Organization(orgId),
        CacheKeys.OrganizationMembers(orgId),
        CacheKeys.OrganizationStats(orgId),
        $"org:{orgId}:*",
        $"team:*:org{orgId}*",
        $"task:*:org{orgId}*"
    ];

    /// <summary>Get all cache keys for a team</summary>
    public static string[] GetTeamKeys(Guid teamId) =>
    [
        CacheKeys.Team(teamId),
        CacheKeys.TeamMembers(teamId),
        CacheKeys.TeamStats(teamId),
        $"team:{teamId}:*"
    ];

    /// <summary>Get all cache keys for a task</summary>
    public static string[] GetTaskKeys(Guid taskId) =>
    [
        CacheKeys.Task(taskId),
        $"task:{taskId}:*"
    ];

    /// <summary>Get all cache keys for a meeting</summary>
    public static string[] GetMeetingKeys(Guid meetingId) =>
    [
        CacheKeys.Meeting(meetingId),
        CacheKeys.MeetingAttendees(meetingId),
        $"meeting:{meetingId}:*"
    ];
}
