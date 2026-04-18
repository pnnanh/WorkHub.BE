using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using SharedKernel.Interfaces;
using Teams.Domain.Repositories;

namespace Teams.Application.Events;

public sealed class UserDeactivatedRemoveTeamMembershipHandler : IdempotentDomainEventHandler<UserDeactivatedIntegrationEvent>
{
    private readonly ITeamRepository _teamRepository;
    private readonly ITeamsUnitOfWork _unitOfWork;
    private readonly IMembershipCache _membershipCache;

    public UserDeactivatedRemoveTeamMembershipHandler(
        ITeamRepository teamRepository,
        ITeamsUnitOfWork unitOfWork,
        IMembershipCache membershipCache,
        IIdempotencyStore idempotency,
        ILogger<UserDeactivatedRemoveTeamMembershipHandler> logger)
        : base(idempotency, logger)
    {
        _teamRepository = teamRepository;
        _unitOfWork = unitOfWork;
        _membershipCache = membershipCache;
    }

    protected override async Task<string> HandleCoreAsync(UserDeactivatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var teams = await _teamRepository.GetByUserIdAsync(notification.UserId, cancellationToken);
        var updatedCount = 0;

        foreach (var team in teams)
        {
            var result = team.RemoveMemberForSystem(notification.UserId);
            if (result.IsSuccess)
            {
                updatedCount++;
            }
        }

        if (updatedCount > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        await _membershipCache.InvalidateForUserAsync(notification.UserId, cancellationToken);

        Logger.LogInformation(
            "Removed deactivated user {UserId} from {TeamCount} teams",
            notification.UserId,
            updatedCount);

        return $"UserId: {notification.UserId}, TeamsUpdated: {updatedCount}";
    }
}