using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using SharedKernel.Interfaces;

namespace Auth.Application.Events;

public sealed class UserDeactivatedInvalidatePermissionCacheHandler
    : IdempotentDomainEventHandler<UserDeactivatedIntegrationEvent>
{
    private readonly IPermissionCacheInvalidationService _invalidationService;

    public UserDeactivatedInvalidatePermissionCacheHandler(
        IIdempotencyStore idempotency,
        IPermissionCacheInvalidationService invalidationService,
        ILogger<UserDeactivatedInvalidatePermissionCacheHandler> logger)
        : base(idempotency, logger)
    {
        _invalidationService = invalidationService;
    }

    protected override async Task<string> HandleCoreAsync(
        UserDeactivatedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        await _invalidationService.InvalidateUserPermissionsAsync(notification.UserId, cancellationToken);
        return $"Invalidated permission cache for user {notification.UserId}.";
    }
}
