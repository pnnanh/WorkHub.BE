using AuditLog.API;
using Auth.API;
using Calendar.API;
using Chat.API;
using FileStorage.API;
using Meetings.API;
using Notifications.API;
using Organization.API;
using Tasks.API;
using Teams.API;
using Users.API;

namespace WebApi.Extensions;

public static class ModuleExtensions
{
    public static IServiceCollection AddAllModules(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddAuthModule(configuration);
        services.AddUsersModule(configuration);
        services.AddOrganizationModule(configuration);
        services.AddTeamsModule(configuration);
        services.AddTasksModule(configuration);
        services.AddCalendarModule(configuration);
        services.AddMeetingsModule(configuration);
        services.AddChatModule(configuration);
        services.AddNotificationsModule(configuration);
        services.AddFileStorageModule(configuration);
        services.AddAuditLogModule(configuration);

        return services;
    }
}
