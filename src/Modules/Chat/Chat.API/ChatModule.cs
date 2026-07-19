using BuildingBlocks.Persistence;
using Chat.API.Hubs;
using Chat.Application;
using Chat.Application.ReadStores;
using Chat.Application.Services;
using Chat.Domain.Repositories;
using Chat.Infrastructure.EF;
using Chat.Infrastructure.EventHandlers;
using Chat.Infrastructure.ReadStores;
using Chat.Infrastructure.Repositories;
using Chat.Infrastructure.Services;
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

        // L-1: Redis-backed per-room sequence numbers
        services.AddSingleton<IChatSequenceService, RedisChatSequenceService>();

        // CQRS handlers + FluentValidation
        services.AddModuleCqrs<ChatApplicationMarker>();

        // Search index event handlers (L-3)
        services.AddScoped<BuildingBlocks.Domain.IDomainEventHandler<Chat.Domain.Events.MessageSentDomainEvent>, MessageSentSearchIndexHandler>();

        // SignalR is registered globally via AddCachingAndSignalR in WebApi startup.

        return services;
    }

    public static void MapChatHub(this WebApplication app)
    {
        app.MapHub<ChatHub>("/hubs/chat");
    }
}

