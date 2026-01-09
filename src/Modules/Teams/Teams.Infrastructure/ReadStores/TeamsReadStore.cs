using BuildingBlocks.Pagination;
using Microsoft.EntityFrameworkCore;
using Teams.Application.Queries.GetTeamMembers;
using Teams.Application.Queries.ListTeams;
using Teams.Application.ReadStores;
using Teams.Infrastructure.EF;

namespace Teams.Infrastructure.ReadStores;

public sealed class TeamsReadStore : ITeamsReadStore
{
    private readonly TeamsDbContext _context;

    public TeamsReadStore(TeamsDbContext context)
    {
        _context = context;
    }

    public async Task<PagedList<TeamListItemDto>> GetTeamsAsync(
        Guid? organizationId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Teams.AsQueryable();

        if (organizationId.HasValue)
        {
            query = query.Where(t => t.OrganizationId == organizationId.Value);
        }

        var result = query
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new TeamListItemDto(
                t.Id.Value,
                t.OrganizationId,
                t.Name.Value,
                t.LeadId,
                "", // LeadName - will need to join with Users
                t.Status,
                t.Members.Count,
                t.CreatedAt));

        return await result.ToPagedListAsync(pageNumber, pageSize, cancellationToken);
    }

    public async Task<PagedList<TeamListItemDto>> GetUserTeamsAsync(
        Guid userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Teams
            .Where(t => t.Members.Any(m => m.UserId == userId))
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new TeamListItemDto(
                t.Id.Value,
                t.OrganizationId,
                t.Name.Value,
                t.LeadId,
                "", // LeadName - will need to join with Users
                t.Status,
                t.Members.Count,
                t.CreatedAt));

        return await query.ToPagedListAsync(pageNumber, pageSize, cancellationToken);
    }

    public async Task<PagedList<TeamMemberDto>> GetMembersAsync(
        Guid teamId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.TeamMembers
            .Where(m => m.TeamId == teamId)
            .OrderBy(m => m.JoinedAt)
            .Select(m => new TeamMemberDto(
                m.UserId,
                "", // UserName - will need to join with Users
                "", // Email - will need to join with Users
                m.Role,
                m.JoinedAt));

        return await query.ToPagedListAsync(pageNumber, pageSize, cancellationToken);
    }
}
