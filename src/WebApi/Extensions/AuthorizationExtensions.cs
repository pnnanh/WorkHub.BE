using Microsoft.AspNetCore.Authorization;
using SharedKernel.Authorization;
using WebApi.Authorization;

namespace WebApi.Extensions;

/// <summary>
/// Extension methods for configuring permission-based authorization
/// </summary>
public static class AuthorizationExtensions
{
    /// <summary>
    /// Adds permission-based authorization policies
    /// </summary>
    public static IServiceCollection AddPermissionAuthorization(this IServiceCollection services)
    {
        // Register the permission handler
        services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();

        // Build authorization options
        services.AddAuthorizationBuilder()
            // Organization policies
            .AddPolicy(Permissions.OrganizationCreate,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.OrganizationCreate)))
            .AddPolicy(Permissions.OrganizationRead,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.OrganizationRead)))
            .AddPolicy(Permissions.OrganizationUpdate,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.OrganizationUpdate)))
            .AddPolicy(Permissions.OrganizationDelete,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.OrganizationDelete)))
            .AddPolicy(Permissions.OrganizationManageMembers,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.OrganizationManageMembers)))

            // Team policies
            .AddPolicy(Permissions.TeamCreate,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.TeamCreate)))
            .AddPolicy(Permissions.TeamRead,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.TeamRead)))
            .AddPolicy(Permissions.TeamUpdate,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.TeamUpdate)))
            .AddPolicy(Permissions.TeamDelete,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.TeamDelete)))
            .AddPolicy(Permissions.TeamManageMembers,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.TeamManageMembers)))

            // Task policies
            .AddPolicy(Permissions.TaskCreate,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.TaskCreate)))
            .AddPolicy(Permissions.TaskRead,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.TaskRead)))
            .AddPolicy(Permissions.TaskUpdate,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.TaskUpdate)))
            .AddPolicy(Permissions.TaskDelete,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.TaskDelete)))
            .AddPolicy(Permissions.TaskAssign,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.TaskAssign)))
            .AddPolicy(Permissions.TaskComplete,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.TaskComplete)))

            // Meeting policies
            .AddPolicy(Permissions.MeetingCreate,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.MeetingCreate)))
            .AddPolicy(Permissions.MeetingRead,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.MeetingRead)))
            .AddPolicy(Permissions.MeetingUpdate,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.MeetingUpdate)))
            .AddPolicy(Permissions.MeetingDelete,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.MeetingDelete)))
            .AddPolicy(Permissions.MeetingManageAttendees,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.MeetingManageAttendees)))

            // Calendar policies
            .AddPolicy(Permissions.CalendarRead,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.CalendarRead)))
            .AddPolicy(Permissions.CalendarManage,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.CalendarManage)))

            // Chat policies
            .AddPolicy(Permissions.ChatRead,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.ChatRead)))
            .AddPolicy(Permissions.ChatSend,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.ChatSend)))
            .AddPolicy(Permissions.ChatManageRooms,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.ChatManageRooms)))

            // Notification policies
            .AddPolicy(Permissions.NotificationRead,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.NotificationRead)))
            .AddPolicy(Permissions.NotificationManage,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.NotificationManage)))

            // File policies
            .AddPolicy(Permissions.FileUpload,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.FileUpload)))
            .AddPolicy(Permissions.FileDownload,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.FileDownload)))
            .AddPolicy(Permissions.FileDelete,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.FileDelete)))
            .AddPolicy(Permissions.FileManage,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.FileManage)))

            // AuditLog policies
            .AddPolicy(Permissions.AuditLogRead,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.AuditLogRead)))

            // User policies
            .AddPolicy(Permissions.UserRead,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.UserRead)))
            .AddPolicy(Permissions.UserUpdate,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.UserUpdate)))
            .AddPolicy(Permissions.UserManage,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.UserManage)))
            .AddPolicy(Permissions.UserDeactivate,
                policy => policy.AddRequirements(new PermissionRequirement(Permissions.UserDeactivate)));

        return services;
    }
}
