using FluentValidation;
using Meetings.Application.ReadStores;
using Meetings.Domain.Repositories;
using Meetings.Infrastructure.EF;
using Meetings.Infrastructure.ReadStores;
using Meetings.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Meetings.API;

public static class MeetingsModule
{
    public static IServiceCollection AddMeetingsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Add DbContext
        services.AddDbContext<MeetingsDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                sqlOptions =>
                {
                    sqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "meetings");
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(5),
                        errorNumbersToAdd: null);
                }));

        // Add UnitOfWork
        services.AddScoped<SharedKernel.Interfaces.IUnitOfWork>(sp =>
            sp.GetRequiredService<MeetingsDbContext>());

        // Add Repositories
        services.AddScoped<IMeetingRepository, MeetingRepository>();

        // Add Read Stores
        services.AddScoped<IMeetingReadStore, MeetingReadStore>();

        // Add MediatR
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(Application.Commands.CreateMeeting.CreateMeetingCommand).Assembly);
        });

        // Add FluentValidation
        services.AddValidatorsFromAssembly(typeof(Application.Commands.CreateMeeting.CreateMeetingCommand).Assembly);

        return services;
    }
}
