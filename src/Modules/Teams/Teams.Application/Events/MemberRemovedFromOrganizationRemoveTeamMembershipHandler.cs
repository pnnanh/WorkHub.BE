using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Teams.Domain.Repositories;

namespace Teams.Application.Events;

public sealed class MemberRemovedFromOrganizationRemoveTeamMembershipHandler : IdempotentDomainEventHandler<MemberRemovedFromOrganizationIntegrationEvent>
{
    private readonly ITeamRepository _teamRepository;
    private readonly ITeamsUnitOfWork _unitOfWork;

    public MemberRemovedFromOrganizationRemoveTeamMembershipHandler(
        ITeamRepository teamRepository,
        ITeamsUnitOfWork unitOfWork,
        IIdempotencyStore idempotency,
        ILogger<MemberRemovedFromOrganizationRemoveTeamMembershipHandler> logger)
        : base(idempotency, logger)
    {
        _teamRepository = teamRepository;
        _unitOfWork = unitOfWork;
    }

    protected override async Task<string> HandleCoreAsync(MemberRemovedFromOrganizationIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var teams = await _teamRepository.GetByOrganizationIdAsync(notification.OrganizationId, cancellationToken: cancellationToken);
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
            "Removed user {UserId} from {TeamCount} teams in organization {OrganizationId}",
            notification.UserId,
            updatedCount,
            notification.OrganizationId);

        return $"OrganizationId: {notification.OrganizationId}, UserId: {notification.UserId}, TeamsUpdated: {updatedCount}";
    }
}