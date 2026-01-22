namespace SharedKernel.Authorization;

/// <summary>
/// Defines all roles in the system and their associated permissions.
/// Role hierarchy: Owner > Admin > Manager > Member > Guest
/// </summary>
public static class Roles
{
    // Role Names
    public const string Owner = "Owner";
    public const string Admin = "Admin";
    public const string Manager = "Manager";
    public const string Member = "Member";
    public const string Guest = "Guest";

    /// <summary>
    /// Maps roles to their permissions
    /// </summary>
    public static readonly IReadOnlyDictionary<string, HashSet<string>> RolePermissions = new Dictionary<string, HashSet<string>>
    {
        // Owner: Full access to everything
        [Owner] = new(new[]
        {
            // Organization
            Permissions.OrganizationCreate,
            Permissions.OrganizationRead,
            Permissions.OrganizationUpdate,
            Permissions.OrganizationDelete,
            Permissions.OrganizationManageMembers,

            // Team
            Permissions.TeamCreate,
            Permissions.TeamRead,
            Permissions.TeamUpdate,
            Permissions.TeamDelete,
            Permissions.TeamManageMembers,

            // Task
            Permissions.TaskCreate,
            Permissions.TaskRead,
            Permissions.TaskUpdate,
            Permissions.TaskDelete,
            Permissions.TaskAssign,
            Permissions.TaskComplete,

            // Meeting
            Permissions.MeetingCreate,
            Permissions.MeetingRead,
            Permissions.MeetingUpdate,
            Permissions.MeetingDelete,
            Permissions.MeetingManageAttendees,

            // Calendar
            Permissions.CalendarRead,
            Permissions.CalendarManage,

            // Chat
            Permissions.ChatRead,
            Permissions.ChatSend,
            Permissions.ChatManageRooms,

            // Notification
            Permissions.NotificationRead,
            Permissions.NotificationManage,

            // File
            Permissions.FileUpload,
            Permissions.FileDownload,
            Permissions.FileDelete,
            Permissions.FileManage,

            // AuditLog
            Permissions.AuditLogRead,

            // User
            Permissions.UserRead,
            Permissions.UserUpdate,
            Permissions.UserManage,
            Permissions.UserDeactivate
        }),

        // Admin: Almost full access, cannot delete organization
        [Admin] = new(new[]
        {
            // Organization
            Permissions.OrganizationRead,
            Permissions.OrganizationUpdate,
            Permissions.OrganizationManageMembers,

            // Team
            Permissions.TeamCreate,
            Permissions.TeamRead,
            Permissions.TeamUpdate,
            Permissions.TeamDelete,
            Permissions.TeamManageMembers,

            // Task
            Permissions.TaskCreate,
            Permissions.TaskRead,
            Permissions.TaskUpdate,
            Permissions.TaskDelete,
            Permissions.TaskAssign,
            Permissions.TaskComplete,

            // Meeting
            Permissions.MeetingCreate,
            Permissions.MeetingRead,
            Permissions.MeetingUpdate,
            Permissions.MeetingDelete,
            Permissions.MeetingManageAttendees,

            // Calendar
            Permissions.CalendarRead,
            Permissions.CalendarManage,

            // Chat
            Permissions.ChatRead,
            Permissions.ChatSend,
            Permissions.ChatManageRooms,

            // Notification
            Permissions.NotificationRead,
            Permissions.NotificationManage,

            // File
            Permissions.FileUpload,
            Permissions.FileDownload,
            Permissions.FileDelete,
            Permissions.FileManage,

            // AuditLog
            Permissions.AuditLogRead,

            // User
            Permissions.UserRead,
            Permissions.UserUpdate,
            Permissions.UserManage
        }),

        // Manager: Can manage teams and resources within teams
        [Manager] = new(new[]
        {
            // Organization
            Permissions.OrganizationRead,

            // Team
            Permissions.TeamCreate,
            Permissions.TeamRead,
            Permissions.TeamUpdate,
            Permissions.TeamManageMembers,

            // Task
            Permissions.TaskCreate,
            Permissions.TaskRead,
            Permissions.TaskUpdate,
            Permissions.TaskAssign,
            Permissions.TaskComplete,

            // Meeting
            Permissions.MeetingCreate,
            Permissions.MeetingRead,
            Permissions.MeetingUpdate,
            Permissions.MeetingManageAttendees,

            // Calendar
            Permissions.CalendarRead,
            Permissions.CalendarManage,

            // Chat
            Permissions.ChatRead,
            Permissions.ChatSend,

            // Notification
            Permissions.NotificationRead,

            // File
            Permissions.FileUpload,
            Permissions.FileDownload,
            Permissions.FileDelete,

            // User
            Permissions.UserRead
        }),

        // Member: Standard user access
        [Member] = new(new[]
        {
            // Organization
            Permissions.OrganizationRead,

            // Team
            Permissions.TeamRead,

            // Task
            Permissions.TaskCreate,
            Permissions.TaskRead,
            Permissions.TaskUpdate,
            Permissions.TaskComplete,

            // Meeting
            Permissions.MeetingCreate,
            Permissions.MeetingRead,

            // Calendar
            Permissions.CalendarRead,

            // Chat
            Permissions.ChatRead,
            Permissions.ChatSend,

            // Notification
            Permissions.NotificationRead,

            // File
            Permissions.FileUpload,
            Permissions.FileDownload,

            // User
            Permissions.UserRead
        }),

        // Guest: Limited read-only access
        [Guest] = new(new[]
        {
            // Organization
            Permissions.OrganizationRead,

            // Team
            Permissions.TeamRead,

            // Task
            Permissions.TaskRead,

            // Meeting
            Permissions.MeetingRead,

            // Calendar
            Permissions.CalendarRead,

            // Chat
            Permissions.ChatRead,

            // Notification
            Permissions.NotificationRead,

            // File
            Permissions.FileDownload,

            // User
            Permissions.UserRead
        })
    };

    /// <summary>
    /// Get all role names
    /// </summary>
    public static IReadOnlyList<string> GetAllRoles()
    {
        return new[] { Owner, Admin, Manager, Member, Guest }.ToList().AsReadOnly();
    }

    /// <summary>
    /// Check if a role has a specific permission
    /// </summary>
    public static bool HasPermission(string role, string permission)
    {
        return RolePermissions.TryGetValue(role, out var permissions) && permissions.Contains(permission);
    }

    /// <summary>
    /// Get all permissions for a role
    /// </summary>
    public static IReadOnlySet<string> GetPermissions(string role)
    {
        return RolePermissions.TryGetValue(role, out var permissions)
            ? permissions
            : new HashSet<string>();
    }

    /// <summary>
    /// Get role hierarchy level (higher = more permissions)
    /// </summary>
    public static int GetRoleLevel(string role)
    {
        return role switch
        {
            Owner => 5,
            Admin => 4,
            Manager => 3,
            Member => 2,
            Guest => 1,
            _ => 0
        };
    }

    /// <summary>
    /// Check if roleA has higher or equal privileges than roleB
    /// </summary>
    public static bool IsHigherOrEqualRole(string roleA, string roleB)
    {
        return GetRoleLevel(roleA) >= GetRoleLevel(roleB);
    }
}
