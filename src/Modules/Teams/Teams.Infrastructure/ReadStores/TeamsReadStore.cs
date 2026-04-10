using BuildingBlocks.Pagination;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Interfaces;
using Teams.Application.Queries.GetTeamMembers;
using Teams.Application.Queries.GetTeamStatistics;
using Teams.Application.Queries.ListTeams;
using Teams.Application.ReadStores;
using Teams.Infrastructure.EF;

namespace Teams.Infrastructure.ReadStores;

/// <summary>
/// Consolidated read store implementation for all team queries
/// </summary>
public sealed class TeamsReadStore : ITeamsReadStore
{
    private readonly TeamsDbContext _context;
    private readonly IUserIdentityIntegrationService _userIdentityIntegrationService;

    public TeamsReadStore(
        TeamsDbContext context,
        IUserIdentityIntegrationService userIdentityIntegrationService)
    {
        _context = context;
        _userIdentityIntegrationService = userIdentityIntegrationService;
    }

    public async Task<PagedList<TeamListItemDto>> GetTeamsAsync(
        Guid? organizationId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Teams
            .AsNoTracking()
            .AsQueryable();

        if (organizationId.HasValue)
        {
            query = query.Where(t => t.OrganizationId == organizationId.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .ApplyPaging(pageNumber, pageSize)
            .ToListAsync(cancellationToken);

        var paged = PagedList<TeamListItemDto>.Create(
            items.Select(t => new TeamListItemDto(
                t.Id.Value,
                t.OrganizationId,
                t.Name.Value,
                t.LeadId,
                string.Empty,
                t.Status,
                t.Members.Count,
                t.CreatedAt)).ToList(),
            pageNumber,
            pageSize,
            totalCount);

        return await EnrichLeadNamesAsync(paged, cancellationToken);
    }

    public async Task<PagedList<TeamListItemDto>> GetUserTeamsAsync(
        Guid userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Teams
            .AsNoTracking()
            .Where(t => t.Members.Any(m => m.UserId == userId))
            .AsQueryable();

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .ApplyPaging(pageNumber, pageSize)
            .ToListAsync(cancellationToken);

        var paged = PagedList<TeamListItemDto>.Create(
            items.Select(t => new TeamListItemDto(
                t.Id.Value,
                t.OrganizationId,
                t.Name.Value,
                t.LeadId,
                string.Empty,
                t.Status,
                t.Members.Count,
                t.CreatedAt)).ToList(),
            pageNumber,
            pageSize,
            totalCount);

        return await EnrichLeadNamesAsync(paged, cancellationToken);
    }

    public async Task<PagedList<TeamMemberDto>> GetMembersAsync(
        Guid teamId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.TeamMembers
            .AsNoTracking()
            .Where(m => Microsoft.EntityFrameworkCore.EF.Property<Guid>(m, "TeamId_FK") == teamId)
            .AsQueryable();

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(m => m.JoinedAt)
            .ApplyPaging(pageNumber, pageSize)
            .ToListAsync(cancellationToken);

        var paged = PagedList<TeamMemberDto>.Create(
            items.Select(m => new TeamMemberDto(
                m.UserId,
                string.Empty,
                string.Empty,
                m.Role,
                m.JoinedAt)).ToList(),
            pageNumber,
            pageSize,
            totalCount);

        var users = await ResolveUsersAsync(
            paged.Items.Select(i => i.UserId),
            cancellationToken);

        var mapped = paged.Items
            .Select(i =>
            {
                users.TryGetValue(i.UserId, out var user);
                return i with
                {
                    UserName = FormatDisplayName(user),
                    Email = user?.Email ?? string.Empty
                };
            })
            .ToList();

        return PagedList<TeamMemberDto>.Create(mapped, paged.PageNumber, paged.PageSize, paged.TotalCount);
    }

    private async Task<PagedList<TeamListItemDto>> EnrichLeadNamesAsync(
        PagedList<TeamListItemDto> paged,
        CancellationToken cancellationToken)
    {
        var users = await ResolveUsersAsync(
            paged.Items.Select(i => i.LeadId),
            cancellationToken);

        var mapped = paged.Items
            .Select(i =>
            {
                users.TryGetValue(i.LeadId, out var user);
                return i with { LeadName = FormatDisplayName(user) };
            })
            .ToList();

        return PagedList<TeamListItemDto>.Create(mapped, paged.PageNumber, paged.PageSize, paged.TotalCount);
    }

    private async Task<Dictionary<Guid, IntegrationUserInfo>> ResolveUsersAsync(
        IEnumerable<Guid> userIds,
        CancellationToken cancellationToken)
    {
        var distinctUserIds = userIds.Distinct().ToList();
        var resolved = new Dictionary<Guid, IntegrationUserInfo>();

        foreach (var userId in distinctUserIds)
        {
            var user = await _userIdentityIntegrationService.GetByIdAsync(userId, cancellationToken);
            if (user is not null)
                resolved[userId] = user;
        }

        return resolved;
    }

    private static string FormatDisplayName(IntegrationUserInfo? user)
    {
        if (user is null)
            return string.Empty;

        var fullName = $"{user.FirstName} {user.LastName}".Trim();
        if (!string.IsNullOrWhiteSpace(fullName))
            return fullName;

        return user.Email;
    }

    public async Task<TeamStatisticsDto> GetTeamStatisticsAsync(
        Guid teamId,
        CancellationToken cancellationToken)
    {
        var team = await _context.Teams
            .Include(t => t.Members)
            .FirstOrDefaultAsync(t => t.Id.Value == teamId, cancellationToken);

        if (team == null)
        {
            return new TeamStatisticsDto(0, 0, 0, 0, 0, 0);
        }

        var totalMembers = team.Members.Count;
        var activeMembers = team.Members.Count; // All members are active unless removed from collection

        // Note: These would need to query Tasks and Meetings modules
        // For now, returning placeholder values
        var totalTasks = 0;
        var completedTasks = 0;
        var inProgressTasks = 0;
        var totalMeetings = 0;

        return new TeamStatisticsDto(
            totalMembers,
            activeMembers,
            totalTasks,
            completedTasks,
            inProgressTasks,
            totalMeetings
        );
    }
}
