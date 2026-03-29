using BuildingBlocks.Persistence;
using Calendar.Application;
using Calendar.Application.ReadStores;
using Calendar.Domain.Repositories;
using Calendar.Infrastructure.EF;
using Calendar.Infrastructure.ReadStores;
using Calendar.Infrastructure.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Calendar.API;

public static class CalendarModule
{
    public static IServiceCollection AddCalendarModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DbContext + UnitOfWork
        services.AddModuleDbContext<CalendarDbContext, ICalendarUnitOfWork>(configuration, "calendar");

        // Repositories
        services.AddScoped<ICalendarEventRepository, CalendarEventRepository>();

        // Read Stores
        services.AddScoped<ICalendarUserReadStore, CalendarUserReadStore>();

        // CQRS handlers + FluentValidation
        services.AddModuleCqrs<CalendarApplicationMarker>();

        return services;
    }
}

