using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Teams.Domain.Repositories;

namespace Teams.Application.Events;

public sealed class OrganizationArchivedArchiveTeamsHandler : IdempotentDomainEventHandler<OrganizationArchivedIntegrationEvent>
{
    private readonly ITeamRepository _teamRepository;
    private readonly ITeamsUnitOfWork _unitOfWork;

    public OrganizationArchivedArchiveTeamsHandler(
        ITeamRepository teamRepository,
        ITeamsUnitOfWork unitOfWork,
        IIdempotencyStore idempotency,
        ILogger<OrganizationArchivedArchiveTeamsHandler> logger)
        : base(idempotency, logger)
    {
        _teamRepository = teamRepository;
        _unitOfWork = unitOfWork;
    }

    protected override async Task<string> HandleCoreAsync(OrganizationArchivedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var teams = await _teamRepository.GetByOrganizationIdAsync(notification.OrganizationId, cancellationToken: cancellationToken);
        var archivedCount = 0;

        foreach (var team in teams)
        {
            var result = team.ArchiveForSystem();
            if (result.IsSuccess)
            {
                archivedCount++;
            }
        }

        if (archivedCount > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        Logger.LogInformation(
            "Archived {TeamCount} teams for archived organization {OrganizationId}",
            archivedCount,
            notification.OrganizationId);

        return $"OrganizationId: {notification.OrganizationId}, TeamsArchived: {archivedCount}";
    }
}