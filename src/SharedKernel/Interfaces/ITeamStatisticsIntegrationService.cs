namespace SharedKernel.Interfaces;

public interface ITeamStatisticsIntegrationService
{
    Task<int> GetActiveTeamsCountByOrganizationAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default);
}
