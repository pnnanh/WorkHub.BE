using BuildingBlocks.Persistence;
using Calendar.Application;
using Calendar.Application.ReadStores;
using Calendar.Domain.Repositories;
using Calendar.Infrastructure.EF;
using Calendar.Infrastructure.ReadStores;
using Calendar.Infrastructure.Repositories;
using Calendar.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SharedKernel.Interfaces;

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

        // Cross-module integration services
        services.AddScoped<ICalendarScheduleIntegrationService, CalendarScheduleIntegrationService>();

        // CQRS handlers + FluentValidation
        services.AddModuleCqrs<CalendarApplicationMarker>();

        return services;
    }
}

