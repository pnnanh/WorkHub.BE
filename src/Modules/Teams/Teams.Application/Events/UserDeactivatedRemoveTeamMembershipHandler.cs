using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Teams.Domain.Repositories;

namespace Teams.Application.Events;

public sealed class UserDeactivatedRemoveTeamMembershipHandler : IdempotentDomainEventHandler<UserDeactivatedIntegrationEvent>
{
    private readonly ITeamRepository _teamRepository;
    private readonly ITeamsUnitOfWork _unitOfWork;

    public UserDeactivatedRemoveTeamMembershipHandler(
        ITeamRepository teamRepository,
        ITeamsUnitOfWork unitOfWork,
        IIdempotencyStore idempotency,
        ILogger<UserDeactivatedRemoveTeamMembershipHandler> logger)
        : base(idempotency, logger)
    {
        _teamRepository = teamRepository;
        _unitOfWork = unitOfWork;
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

        Logger.LogInformation(
            "Removed deactivated user {UserId} from {TeamCount} teams",
            notification.UserId,
            updatedCount);

        return $"UserId: {notification.UserId}, TeamsUpdated: {updatedCount}";
    }
}