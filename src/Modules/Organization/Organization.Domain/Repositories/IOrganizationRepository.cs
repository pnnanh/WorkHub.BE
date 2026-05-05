using Organization.Domain.Aggregates;
using OrganizationAggregate = Organization.Domain.Aggregates.Organization;

namespace Organization.Domain.Repositories;

public interface IOrganizationRepository
{
    Task<OrganizationAggregate?> GetByIdAsync(OrganizationId id, CancellationToken cancellationToken = default);
    Task<OrganizationAggregate?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
    Task<List<OrganizationAggregate>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<List<OrganizationAggregate>> GetByIdsAsync(IReadOnlyList<OrganizationId> ids, CancellationToken cancellationToken = default);
    Task AddAsync(OrganizationAggregate organization, CancellationToken cancellationToken = default);
    Task UpdateAsync(OrganizationAggregate organization, CancellationToken cancellationToken = default);
    Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken = default);
}
