using BuildingBlocks.Persistence;
using Meetings.Application;
using Meetings.Application.ReadStores;
using Meetings.Domain.Repositories;
using Meetings.Infrastructure.EF;
using Meetings.Infrastructure.ReadStores;
using Meetings.Infrastructure.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Meetings.API;

public static class MeetingsModule
{
    public static IServiceCollection AddMeetingsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DbContext + UnitOfWork
        services.AddModuleDbContext<MeetingsDbContext, IMeetingsUnitOfWork>(configuration, "meetings");

        // Repositories
        services.AddScoped<IMeetingRepository, MeetingRepository>();

        // Read Stores
        services.AddScoped<IMeetingReadStore, MeetingReadStore>();

        // CQRS handlers + FluentValidation
        services.AddModuleCqrs<MeetingsApplicationMarker>();

        return services;
    }
}

