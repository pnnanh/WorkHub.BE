using BuildingBlocks.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Tasks.Application;
using Tasks.Application.ReadStores;
using Tasks.Domain.Repositories;
using Tasks.Infrastructure.EF;
using Tasks.Infrastructure.EventHandlers;
using Tasks.Infrastructure.ReadStores;
using Tasks.Infrastructure.Repositories;

namespace Tasks.API;

public static class TasksModule
{
    public static IServiceCollection AddTasksModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DbContext + UnitOfWork
        services.AddModuleDbContext<TasksDbContext, ITasksUnitOfWork>(configuration, "tasks");

        // Repositories
        services.AddScoped<ITaskRepository, TaskRepository>();

        // Read Stores
        services.AddScoped<ITasksReadStore, TasksReadStore>();

        // CQRS handlers + FluentValidation
        services.AddModuleCqrs<TasksApplicationMarker>();

        // Search index event handlers (L-3)
        services.AddScoped<BuildingBlocks.Domain.IDomainEventHandler<Tasks.Domain.Events.TaskCreatedDomainEvent>, TaskCreatedSearchIndexHandler>();
        services.AddScoped<BuildingBlocks.Domain.IDomainEventHandler<Tasks.Domain.Events.TaskUpdatedDomainEvent>, TaskUpdatedSearchIndexHandler>();
        services.AddScoped<BuildingBlocks.Domain.IDomainEventHandler<Tasks.Domain.Events.TaskDeletedDomainEvent>, TaskDeletedSearchIndexHandler>();

        return services;
    }
}



