using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using SharedKernel.Interfaces;

namespace Organization.Application.Events;

public sealed class MemberAddedToOrganizationInvalidateMembershipCacheHandler
    : IdempotentDomainEventHandler<MemberAddedToOrganizationIntegrationEvent>
{
    private readonly IMembershipCache _membershipCache;

    public MemberAddedToOrganizationInvalidateMembershipCacheHandler(
        IMembershipCache membershipCache,
        IIdempotencyStore idempotency,
        ILogger<MemberAddedToOrganizationInvalidateMembershipCacheHandler> logger)
        : base(idempotency, logger)
    {
        _membershipCache = membershipCache;
    }

    protected override async Task<string> HandleCoreAsync(
        MemberAddedToOrganizationIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        await _membershipCache.InvalidateForOrganizationAsync(notification.OrganizationId, cancellationToken);
        await _membershipCache.InvalidateForUserAsync(notification.UserId, cancellationToken);

        return $"OrganizationId: {notification.OrganizationId}, UserId: {notification.UserId}";
    }
}

public sealed class MemberRemovedFromOrganizationInvalidateMembershipCacheHandler
    : IdempotentDomainEventHandler<MemberRemovedFromOrganizationIntegrationEvent>
{
    private readonly IMembershipCache _membershipCache;

    public MemberRemovedFromOrganizationInvalidateMembershipCacheHandler(
        IMembershipCache membershipCache,
        IIdempotencyStore idempotency,
        ILogger<MemberRemovedFromOrganizationInvalidateMembershipCacheHandler> logger)
        : base(idempotency, logger)
    {
        _membershipCache = membershipCache;
    }

    protected override async Task<string> HandleCoreAsync(
        MemberRemovedFromOrganizationIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        await _membershipCache.InvalidateForOrganizationAsync(notification.OrganizationId, cancellationToken);
        await _membershipCache.InvalidateForUserAsync(notification.UserId, cancellationToken);

        return $"OrganizationId: {notification.OrganizationId}, UserId: {notification.UserId}";
    }
}

public sealed class OrganizationArchivedInvalidateMembershipCacheHandler
    : IdempotentDomainEventHandler<OrganizationArchivedIntegrationEvent>
{
    private readonly IMembershipCache _membershipCache;

    public OrganizationArchivedInvalidateMembershipCacheHandler(
        IMembershipCache membershipCache,
        IIdempotencyStore idempotency,
        ILogger<OrganizationArchivedInvalidateMembershipCacheHandler> logger)
        : base(idempotency, logger)
    {
        _membershipCache = membershipCache;
    }

    protected override async Task<string> HandleCoreAsync(
        OrganizationArchivedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        await _membershipCache.InvalidateForOrganizationAsync(notification.OrganizationId, cancellationToken);
        return $"OrganizationId: {notification.OrganizationId}";
    }
}
