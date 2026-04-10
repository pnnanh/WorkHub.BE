using Teams.Domain.Aggregates;
using TeamAggregate = Teams.Domain.Aggregates.Team;

namespace Teams.Domain.Repositories;

public interface ITeamRepository
{
    Task<TeamAggregate?> GetByIdAsync(TeamId id, CancellationToken cancellationToken = default);
    Task<List<TeamAggregate>> GetByIdsAsync(IReadOnlyList<TeamId> ids, CancellationToken cancellationToken = default);
    Task<TeamAggregate?> GetByNameAsync(Guid organizationId, string name, CancellationToken cancellationToken = default);
    Task<List<TeamAggregate>> GetByOrganizationIdAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<List<TeamAggregate>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task AddAsync(TeamAggregate team, CancellationToken cancellationToken = default);
    Task UpdateAsync(TeamAggregate team, CancellationToken cancellationToken = default);
    Task<bool> ExistsByNameAsync(Guid organizationId, string name, CancellationToken cancellationToken = default);
    Task<(List<TeamAggregate> Teams, int TotalCount)> SearchAsync(Guid organizationId, string? searchTerm, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
}
