using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using SharedKernel.Interfaces;

namespace Auth.Application.Events;

public sealed class MemberAddedInvalidatePermissionCacheHandler
    : IdempotentDomainEventHandler<MemberAddedToOrganizationIntegrationEvent>
{
    private readonly IPermissionCacheInvalidationService _invalidationService;

    public MemberAddedInvalidatePermissionCacheHandler(
        IIdempotencyStore idempotency,
        IPermissionCacheInvalidationService invalidationService,
        ILogger<MemberAddedInvalidatePermissionCacheHandler> logger)
        : base(idempotency, logger)
    {
        _invalidationService = invalidationService;
    }

    protected override async Task<string> HandleCoreAsync(
        MemberAddedToOrganizationIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        await _invalidationService.InvalidateUserPermissionsAsync(notification.UserId, cancellationToken);
        return $"Invalidated permission cache for user {notification.UserId}.";
    }
}
