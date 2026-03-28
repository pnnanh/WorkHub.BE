using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
        // Add DbContext
        services.AddDbContext<NotificationsDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                sqlOptions =>
                {
                    sqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "notifications");
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(5),
                        errorNumbersToAdd: null);
                }));

        // Add UnitOfWork
        services.AddScoped<SharedKernel.Interfaces.IUnitOfWork>(sp =>
            sp.GetRequiredService<NotificationsDbContext>());

        // Add Repositories
        services.AddScoped<INotificationRepository, NotificationRepository>();

        // Add ReadStores
        services.AddScoped<INotificationReadStore, NotificationReadStore>();

        // Add MediatR
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(Application.Commands.SendNotification.SendNotificationCommand).Assembly);
        });

        // Add FluentValidation
        services.AddValidatorsFromAssembly(typeof(Application.Commands.SendNotification.SendNotificationCommand).Assembly);

        // SignalR is registered globally in WebApi

        return services;
    }

    public static void MapNotificationHub(this WebApplication app)
    {
        app.MapHub<Hubs.NotificationHub>("/hubs/notifications");
    }
}
