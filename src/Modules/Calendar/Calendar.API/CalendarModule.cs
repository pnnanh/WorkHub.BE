using Calendar.Application.ReadStores;
using Calendar.Domain.Repositories;
using Calendar.Infrastructure.EF;
using Calendar.Infrastructure.ReadStores;
using Calendar.Infrastructure.Repositories;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Calendar.API;

public static class CalendarModule
{
    public static IServiceCollection AddCalendarModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Add DbContext
        services.AddDbContext<CalendarDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                sqlOptions =>
                {
                    sqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "calendar");
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(5),
                        errorNumbersToAdd: null);
                }));

        // Add UnitOfWork
        services.AddScoped<SharedKernel.Interfaces.IUnitOfWork>(sp =>
            sp.GetRequiredService<CalendarDbContext>());

        // Add Repositories
        services.AddScoped<ICalendarEventRepository, CalendarEventRepository>();
        services.AddScoped<ICalendarUserReadStore, CalendarUserReadStore>();

        // Add MediatR
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(Application.Commands.CreateEvent.CreateEventCommand).Assembly);
        });

        // Add FluentValidation
        services.AddValidatorsFromAssembly(typeof(Application.Commands.CreateEvent.CreateEventCommand).Assembly);

        return services;
    }
}
