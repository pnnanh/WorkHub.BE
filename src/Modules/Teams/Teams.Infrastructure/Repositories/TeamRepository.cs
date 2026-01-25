using Microsoft.EntityFrameworkCore;
using Teams.Domain.Aggregates;
using Teams.Domain.Repositories;
using Teams.Infrastructure.EF;
using TeamAggregate = Teams.Domain.Aggregates.Team;

namespace Teams.Infrastructure.Repositories;

public sealed class TeamRepository : ITeamRepository
{
    private readonly TeamsDbContext _context;

    public TeamRepository(TeamsDbContext context)
    {
        _context = context;
    }

    public async Task<TeamAggregate?> GetByIdAsync(
        TeamId id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Teams
            .Include("_members")
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public async Task<TeamAggregate?> GetByNameAsync(
        Guid organizationId,
        string name,
        CancellationToken cancellationToken = default)
    {
        return await _context.Teams
            .Include("_members")
            .FirstOrDefaultAsync(t => t.OrganizationId == organizationId && t.Name.Value == name, cancellationToken);
    }

    public async Task<List<TeamAggregate>> GetByOrganizationIdAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Teams
            .Include("_members")
            .Where(t => t.OrganizationId == organizationId)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<TeamAggregate>> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Teams
            .Include("_members")
            .Where(t => t.Members.Any(m => m.UserId == userId))
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        TeamAggregate team,
        CancellationToken cancellationToken = default)
    {
        await _context.Teams.AddAsync(team, cancellationToken);
    }

    public Task UpdateAsync(
        TeamAggregate team,
        CancellationToken cancellationToken = default)
    {
        _context.Teams.Update(team);
        return Task.CompletedTask;
    }

    public async Task<bool> ExistsByNameAsync(
            Guid organizationId,
            string name,
            CancellationToken cancellationToken = default)
        {
            return await _context.Teams
                .AnyAsync(t => t.OrganizationId == organizationId && t.Name.Value == name, cancellationToken);
        }

        public async Task<(List<TeamAggregate> Teams, int TotalCount)> SearchAsync(
            Guid organizationId,
            string? searchTerm,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            var query = _context.Teams
                .Include("_members")
                .Where(t => t.OrganizationId == organizationId)
                .Where(t => t.Status == SharedKernel.Domain.Enums.TeamStatus.Active);

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                query = query.Where(t => 
                    t.Name.Value.Contains(searchTerm) || 
                    (t.Description != null && t.Description.Contains(searchTerm)));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var teams = await query
                .OrderBy(t => t.Name.Value)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return (teams, totalCount);
        }
    }
