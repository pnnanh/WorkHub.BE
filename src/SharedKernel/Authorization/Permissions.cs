namespace SharedKernel.Authorization;

/// <summary>
/// Defines all permissions in the system.
/// Format: {resource}:{action}
/// </summary>
public static class Permissions
{
    // Organization Permissions
    public const string OrganizationCreate = "organization:create";
    public const string OrganizationRead = "organization:read";
    public const string OrganizationUpdate = "organization:update";
    public const string OrganizationDelete = "organization:delete";
    public const string OrganizationManageMembers = "organization:manage-members";

    // Team Permissions
    public const string TeamCreate = "team:create";
    public const string TeamRead = "team:read";
    public const string TeamUpdate = "team:update";
    public const string TeamDelete = "team:delete";
    public const string TeamManageMembers = "team:manage-members";

    // Task Permissions
    public const string TaskCreate = "task:create";
    public const string TaskRead = "task:read";
    public const string TaskUpdate = "task:update";
    public const string TaskDelete = "task:delete";
    public const string TaskAssign = "task:assign";
    public const string TaskComplete = "task:complete";

    // Meeting Permissions
    public const string MeetingCreate = "meeting:create";
    public const string MeetingRead = "meeting:read";
    public const string MeetingUpdate = "meeting:update";
    public const string MeetingDelete = "meeting:delete";
    public const string MeetingManageAttendees = "meeting:manage-attendees";

    // Calendar Permissions
    public const string CalendarRead = "calendar:read";
    public const string CalendarManage = "calendar:manage";

    // Chat Permissions
    public const string ChatRead = "chat:read";
    public const string ChatSend = "chat:send";
    public const string ChatManageRooms = "chat:manage-rooms";

    // Notification Permissions
    public const string NotificationRead = "notification:read";
    public const string NotificationManage = "notification:manage";

    // File Permissions
    public const string FileUpload = "file:upload";
    public const string FileDownload = "file:download";
    public const string FileDelete = "file:delete";
    public const string FileManage = "file:manage";

    // AuditLog Permissions
    public const string AuditLogRead = "auditlog:read";

    // User Management Permissions
    public const string UserRead = "user:read";
    public const string UserUpdate = "user:update";
    public const string UserManage = "user:manage";
    public const string UserDeactivate = "user:deactivate";

    /// <summary>
    /// Get all permissions in the system
    /// </summary>
    public static IReadOnlyList<string> GetAllPermissions()
    {
        return typeof(Permissions)
            .GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(f => f.FieldType == typeof(string))
            .Select(f => (string)f.GetValue(null)!)
            .ToList()
            .AsReadOnly();
    }

    /// <summary>
    /// Get permissions by resource
    /// </summary>
    public static IReadOnlyList<string> GetPermissionsByResource(string resource)
    {
        return GetAllPermissions()
            .Where(p => p.StartsWith($"{resource}:", StringComparison.OrdinalIgnoreCase))
            .ToList()
            .AsReadOnly();
    }
}
