using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using SharedKernel.Interfaces;

namespace Teams.Application.Events;

public sealed class TeamMemberAddedInvalidateMembershipCacheHandler
    : IdempotentDomainEventHandler<TeamMemberAddedIntegrationEvent>
{
    private readonly IMembershipCache _membershipCache;

    public TeamMemberAddedInvalidateMembershipCacheHandler(
        IMembershipCache membershipCache,
        IIdempotencyStore idempotency,
        ILogger<TeamMemberAddedInvalidateMembershipCacheHandler> logger)
        : base(idempotency, logger)
    {
        _membershipCache = membershipCache;
    }

    protected override async Task<string> HandleCoreAsync(
        TeamMemberAddedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        await _membershipCache.InvalidateForTeamAsync(notification.TeamId, cancellationToken);
        await _membershipCache.InvalidateForUserAsync(notification.UserId, cancellationToken);

        return $"TeamId: {notification.TeamId}, UserId: {notification.UserId}";
    }
}

public sealed class TeamMemberRemovedInvalidateMembershipCacheHandler
    : IdempotentDomainEventHandler<TeamMemberRemovedIntegrationEvent>
{
    private readonly IMembershipCache _membershipCache;

    public TeamMemberRemovedInvalidateMembershipCacheHandler(
        IMembershipCache membershipCache,
        IIdempotencyStore idempotency,
        ILogger<TeamMemberRemovedInvalidateMembershipCacheHandler> logger)
        : base(idempotency, logger)
    {
        _membershipCache = membershipCache;
    }

    protected override async Task<string> HandleCoreAsync(
        TeamMemberRemovedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        await _membershipCache.InvalidateForTeamAsync(notification.TeamId, cancellationToken);
        await _membershipCache.InvalidateForUserAsync(notification.UserId, cancellationToken);

        return $"TeamId: {notification.TeamId}, UserId: {notification.UserId}";
    }
}

public sealed class TeamArchivedInvalidateMembershipCacheHandler
    : IdempotentDomainEventHandler<TeamArchivedIntegrationEvent>
{
    private readonly IMembershipCache _membershipCache;

    public TeamArchivedInvalidateMembershipCacheHandler(
        IMembershipCache membershipCache,
        IIdempotencyStore idempotency,
        ILogger<TeamArchivedInvalidateMembershipCacheHandler> logger)
        : base(idempotency, logger)
    {
        _membershipCache = membershipCache;
    }

    protected override async Task<string> HandleCoreAsync(
        TeamArchivedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        await _membershipCache.InvalidateForTeamAsync(notification.TeamId, cancellationToken);
        return $"TeamId: {notification.TeamId}";
    }
}
