using BuildingBlocks.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Application;
using Notifications.Application.ReadStores;
using Notifications.Domain.Repositories;
using Notifications.Infrastructure.EF;
using Notifications.Infrastructure.ReadStores;
using Notifications.Infrastructure.Repositories;

namespace Notifications.API;

public static class NotificationsModule
{
    public static IServiceCollection AddNotificationsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DbContext + UnitOfWork
        services.AddModuleDbContext<NotificationsDbContext, INotificationsUnitOfWork>(configuration, "notifications");

        // Repositories
        services.AddScoped<INotificationRepository, NotificationRepository>();

        // Read Stores
        services.AddScoped<INotificationReadStore, NotificationReadStore>();
        services.AddScoped<INotificationSettingsStore, NotificationSettingsStore>();

        // CQRS handlers + FluentValidation
        services.AddModuleCqrs<NotificationsApplicationMarker>();

        return services;
    }

    public static void MapNotificationHub(this WebApplication app)
    {
        app.MapHub<Hubs.NotificationHub>("/hubs/notifications");
    }
}

