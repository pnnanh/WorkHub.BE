using Chat.API.Hubs;
using Chat.Application.ReadStores;
using Chat.Domain.Repositories;
using Chat.Infrastructure.EF;
using Chat.Infrastructure.ReadStores;
using Chat.Infrastructure.Repositories;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Chat.API;

public static class ChatModule
{
    public static IServiceCollection AddChatModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Add DbContext
        services.AddDbContext<ChatDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                sqlOptions =>
                {
                    sqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "chat");
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(5),
                        errorNumbersToAdd: null);
                }));

        // Add UnitOfWork
        services.AddScoped<SharedKernel.Interfaces.IUnitOfWork>(sp =>
            sp.GetRequiredService<ChatDbContext>());

        // Add Repositories
        services.AddScoped<IChatRoomRepository, ChatRoomRepository>();
        services.AddScoped<IMessageRepository, MessageRepository>();

        // Add ReadStores
        services.AddScoped<IChatReadStore, ChatReadStore>();

        // Add MediatR
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(Application.Commands.CreateRoom.CreateRoomCommand).Assembly);
        });

        // Add FluentValidation
        services.AddValidatorsFromAssembly(typeof(Application.Commands.CreateRoom.CreateRoomCommand).Assembly);

        // Add SignalR
        services.AddSignalR();

        return services;
    }

    public static void MapChatHub(this WebApplication app)
    {
        app.MapHub<ChatHub>("/hubs/chat");
    }
}
