namespace SharedKernel.Caching;

/// <summary>
/// Standardized cache keys for all modules.
/// Format: {module}:{resource}:{id}[:{detail}]
/// Modules can use these helpers without depending on Infrastructure.
/// </summary>
public static class CacheKeys
{
    // ========================================
    // AUTH MODULE
    // ========================================

    /// <summary>User effective permissions. TTL: RealTime (2 min) unless overridden by query.</summary>
    public static string AuthPermissions(Guid userId) => $"auth:permissions:{userId}";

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
    
    /// <summary>
    /// Standard Time-To-Live values for cache entries.
    /// Use these consistently across all modules.
    /// </summary>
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
    // TAG-BASED CACHE KEYS
    // ========================================
    
    /// <summary>
    /// Tag-based cache keys for bulk invalidation.
    /// Tags allow invalidating all related cache entries at once.
    /// Example: When a user profile changes, invalidate all caches tagged with that user.
    /// </summary>
    public static class Tags
    {
        // User-related tags
        /// <summary>Tag for all cache entries related to a specific user</summary>
        public static string UserTag(Guid userId) => $"tag:user:{userId}";
        
        /// <summary>Tag for all cache entries related to user lists</summary>
        public static string UserList => "tag:users:list";

        // Organization-related tags
        /// <summary>Tag for all cache entries related to a specific organization</summary>
        public static string OrganizationTag(Guid orgId) => $"tag:org:{orgId}";
        
        /// <summary>Tag for all cache entries related to organization members</summary>
        public static string OrganizationMembersTag(Guid orgId) => $"tag:org:{orgId}:members";
        
        /// <summary>Tag for all cache entries related to organization lists</summary>
        public static string OrganizationList => "tag:orgs:list";

        // Team-related tags
        /// <summary>Tag for all cache entries related to a specific team</summary>
        public static string TeamTag(Guid teamId) => $"tag:team:{teamId}";
        
        /// <summary>Tag for all cache entries related to team members</summary>
        public static string TeamMembersTag(Guid teamId) => $"tag:team:{teamId}:members";
        
        /// <summary>Tag for teams in an organization</summary>
        public static string TeamsByOrgTag(Guid orgId) => $"tag:org:{orgId}:teams";

        // Task-related tags
        /// <summary>Tag for all cache entries related to a specific task</summary>
        public static string TaskTag(Guid taskId) => $"tag:task:{taskId}";
        
        /// <summary>Tag for tasks assigned to a user</summary>
        public static string TasksByUserTag(Guid userId) => $"tag:tasks:user:{userId}";
        
        /// <summary>Tag for tasks in an organization</summary>
        public static string TasksByOrgTag(Guid orgId) => $"tag:tasks:org:{orgId}";

        // Meeting-related tags
        /// <summary>Tag for all cache entries related to a specific meeting</summary>
        public static string MeetingTag(Guid meetingId) => $"tag:meeting:{meetingId}";
        
        /// <summary>Tag for meetings for a user</summary>
        public static string MeetingsByUserTag(Guid userId) => $"tag:meetings:user:{userId}";

        // Chat-related tags
        /// <summary>Tag for all cache entries related to a chat room</summary>
        public static string ChatRoomTag(Guid roomId) => $"tag:chat:room:{roomId}";
        
        /// <summary>Tag for chat rooms for a user</summary>
        public static string ChatRoomsByUserTag(Guid userId) => $"tag:chat:user:{userId}";

        // Notification-related tags
        /// <summary>Tag for all notifications for a user</summary>
        public static string NotificationsByUserTag(Guid userId) => $"tag:notifications:user:{userId}";

        // Calendar-related tags
        /// <summary>Tag for calendar entries for a user</summary>
        public static string CalendarByUserTag(Guid userId) => $"tag:calendar:user:{userId}";
        
        /// <summary>Tag for calendar entries on a specific date</summary>
        public static string CalendarByDateTag(Guid userId, DateOnly date) => $"tag:calendar:user:{userId}:{date:yyyy-MM-dd}";

        // File-related tags
        /// <summary>Tag for files related to an entity</summary>
        public static string FilesByEntityTag(string entityType, Guid entityId) => $"tag:files:{entityType}:{entityId}";
    }
}
