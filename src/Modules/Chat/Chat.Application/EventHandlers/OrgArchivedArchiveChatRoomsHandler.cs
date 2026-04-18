using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;

namespace Chat.Application.EventHandlers;

public sealed class OrgArchivedArchiveChatRoomsHandler
    : IdempotentDomainEventHandler<OrganizationArchivedIntegrationEvent>
{
    public OrgArchivedArchiveChatRoomsHandler(
        IIdempotencyStore idempotency,
        ILogger<OrgArchivedArchiveChatRoomsHandler> logger)
        : base(idempotency, logger)
    {
    }

    protected override Task<string> HandleCoreAsync(
        OrganizationArchivedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        // Chat rooms currently do not carry OrganizationId, so this handler is intentionally
        // idempotent no-op until room scoping metadata is introduced.
        Logger.LogInformation(
            "Received OrganizationArchived event for {OrganizationId}; no-op because ChatRoom has no organization scope metadata yet.",
            notification.OrganizationId);

        return Task.FromResult($"OrganizationId: {notification.OrganizationId}, RoomsArchived: 0");
    }
}
