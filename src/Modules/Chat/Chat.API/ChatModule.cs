using BuildingBlocks.Persistence;
using Chat.API.Hubs;
using Chat.Application;
using Chat.Application.ReadStores;
using Chat.Domain.Repositories;
using Chat.Infrastructure.EF;
using Chat.Infrastructure.ReadStores;
using Chat.Infrastructure.Repositories;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Chat.API;

public static class ChatModule
{
    public static IServiceCollection AddChatModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DbContext + UnitOfWork
        services.AddModuleDbContext<ChatDbContext, IChatUnitOfWork>(configuration, "chat");

        // Repositories
        services.AddScoped<IChatRoomRepository, ChatRoomRepository>();
        services.AddScoped<IMessageRepository, MessageRepository>();

        // Read Stores
        services.AddScoped<IChatReadStore, ChatReadStore>();

        // CQRS handlers + FluentValidation
        services.AddModuleCqrs<ChatApplicationMarker>();

        // SignalR
        services.AddSignalR();

        return services;
    }

    public static void MapChatHub(this WebApplication app)
    {
        app.MapHub<ChatHub>("/hubs/chat");
    }
}

