using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Tasks.Application.ReadStores;
using Tasks.Domain.Repositories;
using Tasks.Infrastructure.EF;
using Tasks.Infrastructure.ReadStores;
using Tasks.Infrastructure.Repositories;

namespace Tasks.API;

public static class TasksModule
{
    public static IServiceCollection AddTasksModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Add DbContext
        services.AddDbContext<TasksDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                b => b.MigrationsHistoryTable("__EFMigrationsHistory", "tasks")));

        // Add UnitOfWork
        services.AddScoped<SharedKernel.Interfaces.IUnitOfWork>(sp =>
            sp.GetRequiredService<TasksDbContext>());

        // Add Repositories
        services.AddScoped<ITaskRepository, TaskRepository>();

        // Add Read Stores
        services.AddScoped<ITasksReadStore, TasksReadStore>();

        // Add MediatR
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(Application.Commands.CreateTask.CreateTaskCommand).Assembly);
        });

        // Add FluentValidation
        services.AddValidatorsFromAssembly(typeof(Application.Commands.CreateTask.CreateTaskCommand).Assembly);

        return services;
    }
}
