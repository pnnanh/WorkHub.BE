using Microsoft.EntityFrameworkCore;
using BuildingBlocks.Persistence;
using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;
using Organization.Infrastructure.EF;
using OrganizationAggregate = Organization.Domain.Aggregates.Organization;

namespace Organization.Infrastructure.Repositories;

public sealed class OrganizationRepository : EfRepositoryBase<OrganizationAggregate, OrganizationDbContext>, IOrganizationRepository
{
    public OrganizationRepository(OrganizationDbContext context) : base(context) { }

    public async Task<OrganizationAggregate?> GetByIdAsync(
        OrganizationId id, 
        CancellationToken cancellationToken = default)
    {
        return await _context.Organizations
            .Include("_members")
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
    }

    public async Task<OrganizationAggregate?> GetByNameAsync(
        string name, 
        CancellationToken cancellationToken = default)
    {
        return await _context.Organizations
            .Include("_members")
            .FirstOrDefaultAsync(o => o.Name.Value == name, cancellationToken);
    }

    public async Task<List<OrganizationAggregate>> GetByUserIdAsync(
        Guid userId, 
        CancellationToken cancellationToken = default)
    {
        return await _context.Organizations
            .Include("_members")
            .Where(o => o.Members.Any(m => m.UserId == userId))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<OrganizationAggregate>> GetByIdsAsync(
        IReadOnlyList<OrganizationId> ids,
        CancellationToken cancellationToken = default)
    {
        var rawIds = ids.Select(id => id.Value).ToList();
        return await _context.Organizations
            .Include("_members")
            .Where(o => rawIds.Contains(o.Id.Value))
            .ToListAsync(cancellationToken);
    }

    public Task AddAsync(
        OrganizationAggregate organization, 
        CancellationToken cancellationToken = default)
        => AddEntityAsync(organization, cancellationToken);

    public Task UpdateAsync(
        OrganizationAggregate organization, 
        CancellationToken cancellationToken = default)
        => UpdateEntityAsync(organization);

    public async Task<bool> ExistsByNameAsync(
        string name, 
        CancellationToken cancellationToken = default)
    {
        return await _context.Organizations
            .AnyAsync(o => o.Name.Value == name, cancellationToken);
    }
}
