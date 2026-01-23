namespace SharedKernel.Caching;

/// <summary>
/// Standardized cache key helpers for application layer.
/// Modules can use these helpers without depending on Infrastructure.
/// </summary>
public static class CacheKeyHelper
{
    // Task keys
    public static string Task(Guid taskId) => $"task:{taskId}";
    public static string TaskComments(Guid taskId, int page) => $"task:{taskId}:comments:page{page}";
    
    // User keys
    public static string UserProfile(Guid userId) => $"user:profile:{userId}";
    
    // Organization keys
    public static string Organization(Guid orgId) => $"org:{orgId}";
    public static string OrganizationStats(Guid orgId) => $"org:{orgId}:stats";
    
    // Team keys
    public static string Team(Guid teamId) => $"team:{teamId}";
    public static string TeamStats(Guid teamId) => $"team:{teamId}:stats";
    
    // Meeting keys
    public static string Meeting(Guid meetingId) => $"meeting:{meetingId}";
    public static string UpcomingMeetings(Guid userId) => $"meeting:upcoming:user{userId}";
    
    // TTL values
    public static class TTL
    {
        public static readonly TimeSpan VeryShort = TimeSpan.FromMinutes(1);
        public static readonly TimeSpan RealTime = TimeSpan.FromMinutes(2);
        public static readonly TimeSpan Short = TimeSpan.FromMinutes(5);
        public static readonly TimeSpan Medium = TimeSpan.FromMinutes(15);
        public static readonly TimeSpan Long = TimeSpan.FromMinutes(30);
        public static readonly TimeSpan VeryLong = TimeSpan.FromHours(1);
    }
}
