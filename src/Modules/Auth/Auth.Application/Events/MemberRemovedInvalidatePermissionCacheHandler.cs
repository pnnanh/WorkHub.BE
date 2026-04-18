using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using SharedKernel.Interfaces;

namespace Auth.Application.Events;

public sealed class MemberRemovedInvalidatePermissionCacheHandler
    : IdempotentDomainEventHandler<MemberRemovedFromOrganizationIntegrationEvent>
{
    private readonly IPermissionCacheInvalidationService _invalidationService;

    public MemberRemovedInvalidatePermissionCacheHandler(
        IIdempotencyStore idempotency,
        IPermissionCacheInvalidationService invalidationService,
        ILogger<MemberRemovedInvalidatePermissionCacheHandler> logger)
        : base(idempotency, logger)
    {
        _invalidationService = invalidationService;
    }

    protected override async Task<string> HandleCoreAsync(
        MemberRemovedFromOrganizationIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        await _invalidationService.InvalidateUserPermissionsAsync(notification.UserId, cancellationToken);
        return $"Invalidated permission cache for user {notification.UserId}.";
    }
}
