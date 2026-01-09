using Microsoft.EntityFrameworkCore;
using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;
using Organization.Infrastructure.EF;
using OrganizationAggregate = Organization.Domain.Aggregates.Organization;

namespace Organization.Infrastructure.Repositories;

public sealed class OrganizationRepository : IOrganizationRepository
{
    private readonly OrganizationDbContext _context;

    public OrganizationRepository(OrganizationDbContext context)
    {
        _context = context;
    }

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

    public async Task AddAsync(
        OrganizationAggregate organization, 
        CancellationToken cancellationToken = default)
    {
        await _context.Organizations.AddAsync(organization, cancellationToken);
    }

    public Task UpdateAsync(
        OrganizationAggregate organization, 
        CancellationToken cancellationToken = default)
    {
        _context.Organizations.Update(organization);
        return Task.CompletedTask;
    }

    public async Task<bool> ExistsByNameAsync(
        string name, 
        CancellationToken cancellationToken = default)
    {
        return await _context.Organizations
            .AnyAsync(o => o.Name.Value == name, cancellationToken);
    }
}
