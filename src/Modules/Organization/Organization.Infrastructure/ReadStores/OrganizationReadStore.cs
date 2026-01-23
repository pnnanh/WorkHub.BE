using BuildingBlocks.Pagination;
using Microsoft.EntityFrameworkCore;
using Organization.Application.Queries.GetOrganizationStatistics;
using Organization.Application.Queries.ListMembers;
using Organization.Application.Queries.ListOrganizations;
using Organization.Application.ReadStores;
using Organization.Infrastructure.EF;

namespace Organization.Infrastructure.ReadStores;

public sealed class OrganizationReadStore : IOrganizationReadStore
{
    private readonly OrganizationDbContext _context;

    public OrganizationReadStore(OrganizationDbContext context)
    {
        _context = context;
    }

    public async Task<PagedList<OrganizationListItemDto>> GetOrganizationsAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Organizations
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new OrganizationListItemDto(
                o.Id.Value,
                o.Name.Value,
                o.Industry,
                o.LogoUrl,
                o.Status,
                o.Members.Count,
                o.CreatedAt));

        return await query.ToPagedListAsync(pageNumber, pageSize, cancellationToken);
    }

    public async Task<PagedList<OrganizationListItemDto>> GetUserOrganizationsAsync(
        Guid userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Organizations
            .Where(o => o.Members.Any(m => m.UserId == userId))
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new OrganizationListItemDto(
                o.Id.Value,
                o.Name.Value,
                o.Industry,
                o.LogoUrl,
                o.Status,
                o.Members.Count,
                o.CreatedAt));

        return await query.ToPagedListAsync(pageNumber, pageSize, cancellationToken);
    }

    public async Task<PagedList<OrganizationMemberDto>> GetMembersAsync(
        Guid organizationId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.OrganizationMembers
            .Where(m => m.OrganizationId == organizationId)
            .OrderBy(m => m.JoinedAt)
            .Select(m => new OrganizationMemberDto(
                m.UserId,
                "", // UserName - will need to join with Users context
                "", // Email - will need to join with Users context
                m.Role,
                m.JoinedAt));

        return await query.ToPagedListAsync(pageNumber, pageSize, cancellationToken);
    }

    public async Task<OrganizationStatisticsDto> GetOrganizationStatisticsAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var org = await _context.Organizations
            .Include(o => o.Members)
            .FirstOrDefaultAsync(o => o.Id.Value == organizationId, cancellationToken);

        if (org == null)
        {
            return new OrganizationStatisticsDto(0, 0, 0, 0, 0, 0);
        }

        var totalMembers = org.Members.Count;
        var activeMembers = org.Members.Count; // All members are active unless removed

        // Note: Cross-module statistics would require querying other modules
        // For now, returning placeholder values
        var totalTeams = 0;
        var totalTasks = 0;
        var completedTasks = 0;
        var totalMeetings = 0;

        return new OrganizationStatisticsDto(
            totalMembers,
            activeMembers,
            totalTeams,
            totalTasks,
            completedTasks,
            totalMeetings
        );
    }
}
