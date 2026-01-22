namespace Infrastructure.Caching;

/// <summary>
/// Standardized cache keys for all modules.
/// Format: {module}:{resource}:{id}[:{detail}]
/// </summary>
public static class CacheKeys
{
    // ========================================
    // USER MODULE
    // ========================================
    
    /// <summary>User profile by ID. TTL: Medium (15 min)</summary>
    public static string UserProfile(Guid userId) => $"user:profile:{userId}";
    
    /// <summary>User preferences. TTL: Long (30 min)</summary>
    public static string UserPreferences(Guid userId) => $"user:preferences:{userId}";
    
    /// <summary>User by email. TTL: Long (30 min)</summary>
    public static string UserByEmail(string email) => $"user:email:{email.ToLowerInvariant()}";
    
    /// <summary>User search results. TTL: Short (5 min)</summary>
    public static string UserSearch(string searchTerm, int page) => $"user:search:{searchTerm.ToLowerInvariant()}:page{page}";

    // ========================================
    // ORGANIZATION MODULE
    // ========================================
    
    /// <summary>Organization by ID. TTL: Medium (15 min)</summary>
    public static string Organization(Guid orgId) => $"org:{orgId}";
    
    /// <summary>Organization members. TTL: Medium (15 min)</summary>
    public static string OrganizationMembers(Guid orgId) => $"org:{orgId}:members";
    
    /// <summary>Organization statistics. TTL: Short (5 min)</summary>
    public static string OrganizationStats(Guid orgId) => $"org:{orgId}:stats";
    
    /// <summary>All organizations list. TTL: Short (5 min)</summary>
    public static string OrganizationsList(int page) => $"org:list:page{page}";

    // ========================================
    // TEAM MODULE
    // ========================================
    
    /// <summary>Team by ID. TTL: Medium (15 min)</summary>
    public static string Team(Guid teamId) => $"team:{teamId}";
    
    /// <summary>Team members. TTL: Medium (15 min)</summary>
    public static string TeamMembers(Guid teamId) => $"team:{teamId}:members";
    
    /// <summary>Team statistics. TTL: Short (5 min)</summary>
    public static string TeamStats(Guid teamId) => $"team:{teamId}:stats";
    
    /// <summary>Teams by organization. TTL: Short (5 min)</summary>
    public static string TeamsByOrg(Guid orgId) => $"org:{orgId}:teams";

    // ========================================
    // TASK MODULE
    // ========================================
    
    /// <summary>Task by ID. TTL: Short (5 min)</summary>
    public static string Task(Guid taskId) => $"task:{taskId}";
    
    /// <summary>Task comments. TTL: Short (5 min)</summary>
    public static string TaskComments(Guid taskId, int page) => $"task:{taskId}:comments:page{page}";
    
    /// <summary>Task statistics. TTL: Short (5 min)</summary>
    public static string TaskStats(Guid orgId) => $"task:stats:org{orgId}";
    
    /// <summary>Overdue tasks. TTL: VeryShort (2 min)</summary>
    public static string OverdueTasks(Guid orgId) => $"task:overdue:org{orgId}";
    
    /// <summary>Tasks search results. TTL: VeryShort (2 min)</summary>
    public static string TasksSearch(Guid orgId, string filters) => $"task:search:org{orgId}:{filters}";

    // ========================================
    // MEETING MODULE
    // ========================================
    
    /// <summary>Meeting by ID. TTL: Short (5 min)</summary>
    public static string Meeting(Guid meetingId) => $"meeting:{meetingId}";
    
    /// <summary>Upcoming meetings. TTL: VeryShort (2 min)</summary>
    public static string UpcomingMeetings(Guid userId) => $"meeting:upcoming:user{userId}";
    
    /// <summary>Meeting attendees. TTL: Short (5 min)</summary>
    public static string MeetingAttendees(Guid meetingId) => $"meeting:{meetingId}:attendees";
    
    /// <summary>Meeting search results. TTL: VeryShort (2 min)</summary>
    public static string MeetingsSearch(Guid orgId, string filters) => $"meeting:search:org{orgId}:{filters}";

    // ========================================
    // CALENDAR MODULE
    // ========================================
    
    /// <summary>Calendar events for a date. TTL: Short (5 min)</summary>
    public static string CalendarEvents(Guid userId, DateOnly date) => $"calendar:user{userId}:{date:yyyy-MM-dd}";
    
    /// <summary>User availability. TTL: VeryShort (2 min)</summary>
    public static string UserAvailability(Guid userId, DateOnly date) => $"calendar:availability:user{userId}:{date:yyyy-MM-dd}";
    
    /// <summary>Calendar conflicts. TTL: VeryShort (2 min)</summary>
    public static string CalendarConflicts(Guid userId) => $"calendar:conflicts:user{userId}";

    // ========================================
    // NOTIFICATION MODULE
    // ========================================
    
    /// <summary>Unread notification count. TTL: VeryShort (1 min)</summary>
    public static string UnreadNotificationCount(Guid userId) => $"notification:unread:user{userId}";
    
    /// <summary>Notification list. TTL: Short (5 min)</summary>
    public static string NotificationList(Guid userId, int page) => $"notification:list:user{userId}:page{page}";
    
    /// <summary>Notification statistics. TTL: Short (5 min)</summary>
    public static string NotificationStats(Guid userId) => $"notification:stats:user{userId}";
    
    /// <summary>Notification settings. TTL: Long (30 min)</summary>
    public static string NotificationSettings(Guid userId) => $"notification:settings:user{userId}";

    // ========================================
    // CHAT MODULE
    // ========================================
    
    /// <summary>Chat room by ID. TTL: Medium (15 min)</summary>
    public static string ChatRoom(Guid roomId) => $"chat:room:{roomId}";
    
    /// <summary>Chat messages. TTL: Short (5 min)</summary>
    public static string ChatMessages(Guid roomId, int page) => $"chat:room:{roomId}:messages:page{page}";
    
    /// <summary>User's chat rooms. TTL: Short (5 min)</summary>
    public static string UserChatRooms(Guid userId) => $"chat:user:{userId}:rooms";
    
    /// <summary>Unread message count. TTL: VeryShort (1 min)</summary>
    public static string UnreadMessageCount(Guid userId, Guid roomId) => $"chat:unread:user{userId}:room{roomId}";

    // ========================================
    // FILE MODULE
    // ========================================
    
    /// <summary>File metadata. TTL: Long (30 min)</summary>
    public static string FileMetadata(Guid fileId) => $"file:metadata:{fileId}";
    
    /// <summary>Files by entity. TTL: Short (5 min)</summary>
    public static string FilesByEntity(string entityType, Guid entityId) => $"file:entity:{entityType}:{entityId}";
    
    /// <summary>File statistics. TTL: Medium (15 min)</summary>
    public static string FileStats(Guid orgId) => $"file:stats:org{orgId}";

    // ========================================
    // TTL VALUES
    // ========================================
    
    public static class TTL
    {
        /// <summary>1 minute - For highly volatile data (unread counts, etc.)</summary>
        public static readonly TimeSpan VeryShort = TimeSpan.FromMinutes(1);
        
        /// <summary>2 minutes - For real-time data (upcoming events, conflicts)</summary>
        public static readonly TimeSpan RealTime = TimeSpan.FromMinutes(2);
        
        /// <summary>5 minutes - For frequently changing data (lists, searches)</summary>
        public static readonly TimeSpan Short = TimeSpan.FromMinutes(5);
        
        /// <summary>15 minutes - For stable data (profiles, teams)</summary>
        public static readonly TimeSpan Medium = TimeSpan.FromMinutes(15);
        
        /// <summary>30 minutes - For rarely changing data (settings, preferences)</summary>
        public static readonly TimeSpan Long = TimeSpan.FromMinutes(30);
        
        /// <summary>1 hour - For static data (metadata, configurations)</summary>
        public static readonly TimeSpan VeryLong = TimeSpan.FromHours(1);
        
        /// <summary>24 hours - For permanent-like data</summary>
        public static readonly TimeSpan Day = TimeSpan.FromHours(24);
    }

    // ========================================
    // CACHE INVALIDATION HELPERS
    // ========================================
    
    /// <summary>Get all cache keys for a user (for bulk invalidation)</summary>
    public static string[] GetUserKeys(Guid userId) => new[]
    {
        UserProfile(userId),
        UserPreferences(userId),
        NotificationSettings(userId),
        $"user:{userId}:*", // Wildcard for all user-related keys
        $"chat:user:{userId}:*",
        $"notification:*:user{userId}*",
        $"calendar:user{userId}:*"
    };

    /// <summary>Get all cache keys for an organization</summary>
    public static string[] GetOrganizationKeys(Guid orgId) => new[]
    {
        Organization(orgId),
        OrganizationMembers(orgId),
        OrganizationStats(orgId),
        $"org:{orgId}:*",
        $"team:*:org{orgId}*",
        $"task:*:org{orgId}*"
    };

    /// <summary>Get all cache keys for a team</summary>
    public static string[] GetTeamKeys(Guid teamId) => new[]
    {
        Team(teamId),
        TeamMembers(teamId),
        TeamStats(teamId),
        $"team:{teamId}:*"
    };

    /// <summary>Get all cache keys for a task</summary>
    public static string[] GetTaskKeys(Guid taskId) => new[]
    {
        Task(taskId),
        $"task:{taskId}:*"
    };
}
