using Teams.Application.Queries.GetTeamStatistics;

namespace Teams.Application.ReadStores;

public interface ITeamReadStore
{
    Task<TeamStatisticsDto> GetTeamStatisticsAsync(Guid teamId, CancellationToken cancellationToken);
}
