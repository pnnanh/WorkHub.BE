using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;

namespace Chat.Application.EventHandlers;

public sealed class TeamArchivedArchiveChatRoomsHandler
    : IdempotentDomainEventHandler<TeamArchivedIntegrationEvent>
{
    public TeamArchivedArchiveChatRoomsHandler(
        IIdempotencyStore idempotency,
        ILogger<TeamArchivedArchiveChatRoomsHandler> logger)
        : base(idempotency, logger)
    {
    }

    protected override Task<string> HandleCoreAsync(
        TeamArchivedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        // Chat rooms currently do not carry TeamId, so this handler is intentionally
        // idempotent no-op until room scoping metadata is introduced.
        Logger.LogInformation(
            "Received TeamArchived event for {TeamId}; no-op because ChatRoom has no team scope metadata yet.",
            notification.TeamId);

        return Task.FromResult($"TeamId: {notification.TeamId}, RoomsArchived: 0");
    }
}
