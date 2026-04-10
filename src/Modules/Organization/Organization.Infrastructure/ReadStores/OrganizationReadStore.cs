using BuildingBlocks.Pagination;
using Microsoft.EntityFrameworkCore;
using Organization.Application.Queries.GetOrganizationStatistics;
using Organization.Application.Queries.GetPendingInvitations;
using Organization.Application.Queries.ListMembers;
using Organization.Application.Queries.ListOrganizations;
using Organization.Application.ReadStores;
using Organization.Domain.Entities;
using Organization.Infrastructure.EF;
using SharedKernel.Interfaces;

namespace Organization.Infrastructure.ReadStores;

public sealed class OrganizationReadStore : IOrganizationReadStore
{
    private readonly OrganizationDbContext _context;
    private readonly IUserIdentityIntegrationService _userIdentityIntegrationService;
    private readonly ITeamStatisticsIntegrationService _teamStatisticsIntegrationService;

    public OrganizationReadStore(
        OrganizationDbContext context,
        IUserIdentityIntegrationService userIdentityIntegrationService,
        ITeamStatisticsIntegrationService teamStatisticsIntegrationService)
    {
        _context = context;
        _userIdentityIntegrationService = userIdentityIntegrationService;
        _teamStatisticsIntegrationService = teamStatisticsIntegrationService;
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
            .AsNoTracking()
            .Where(m => Microsoft.EntityFrameworkCore.EF.Property<Guid>(m, "OrganizationId_FK") == organizationId)
            .OrderBy(m => m.JoinedAt)
            .AsQueryable();

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .ApplyPaging(pageNumber, pageSize)
            .ToListAsync(cancellationToken);

        var usersById = await ResolveUsersAsync(
            items.Select(m => m.UserId),
            cancellationToken);

        var mapped = items
            .Select(m =>
            {
                usersById.TryGetValue(m.UserId, out var user);
                return new OrganizationMemberDto(
                    m.UserId,
                    FormatDisplayName(user) ?? string.Empty,
                    user?.Email ?? string.Empty,
                    m.Role,
                    m.JoinedAt);
            })
            .ToList();

        return PagedList<OrganizationMemberDto>.Create(mapped, pageNumber, pageSize, totalCount);
    }

    public async Task<OrganizationStatisticsDto> GetOrganizationStatisticsAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var orgExists = await _context.Organizations
            .AsNoTracking()
            .AnyAsync(o => Microsoft.EntityFrameworkCore.EF.Property<Guid>(o, "Id_Guid") == organizationId, cancellationToken);

        if (!orgExists)
        {
            return new OrganizationStatisticsDto(0, 0, 0, 0, 0, 0, 0);
        }

        var totalMembers = await _context.OrganizationMembers
            .AsNoTracking()
            .CountAsync(m => Microsoft.EntityFrameworkCore.EF.Property<Guid>(m, "OrganizationId_FK") == organizationId,
                cancellationToken);

        var activeMembers = totalMembers; // Members table contains active memberships only.
        var totalTeams = await _teamStatisticsIntegrationService.GetActiveTeamsCountByOrganizationAsync(
            organizationId,
            cancellationToken);
        var pendingInvitations = await _context.Invitations
            .AsNoTracking()
            .CountAsync(i => Microsoft.EntityFrameworkCore.EF.Property<Guid>(i, "OrganizationId_FK") == organizationId
                          && i.Status == InvitationStatus.Pending
                          && i.ExpiresAt > DateTime.UtcNow,
                cancellationToken);

        // Note: Cross-module statistics would require querying other modules
        var totalTasks = 0;
        var completedTasks = 0;
        var totalMeetings = 0;

        return new OrganizationStatisticsDto(
            totalMembers,
            activeMembers,
            totalTeams,
            pendingInvitations,
            totalTasks,
            completedTasks,
            totalMeetings
        );
    }

    public async Task<PagedList<InvitationDto>> GetPendingInvitationsAsync(
        Guid organizationId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Invitations
            .AsNoTracking()
            .Where(i => Microsoft.EntityFrameworkCore.EF.Property<Guid>(i, "OrganizationId_FK") == organizationId
                     && i.Status == InvitationStatus.Pending
                     && i.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(i => i.CreatedAt)
            .AsQueryable();

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .ApplyPaging(pageNumber, pageSize)
            .ToListAsync(cancellationToken);

        var usersById = await ResolveUsersAsync(
            items.Select(i => i.InvitedByUserId),
            cancellationToken);

        var mapped = items
            .Select(i =>
            {
                usersById.TryGetValue(i.InvitedByUserId, out var user);
                return new InvitationDto(
                    i.Id,
                    i.Email,
                    i.Role.ToString(),
                    i.CreatedAt,
                    i.ExpiresAt,
                    i.InvitedByUserId,
                    FormatDisplayName(user));
            })
            .ToList();

        return PagedList<InvitationDto>.Create(mapped, pageNumber, pageSize, totalCount);
    }

    private async Task<Dictionary<Guid, IntegrationUserInfo>> ResolveUsersAsync(
        IEnumerable<Guid> userIds,
        CancellationToken cancellationToken)
    {
        var resolved = new Dictionary<Guid, IntegrationUserInfo>();
        foreach (var userId in userIds.Distinct())
        {
            var user = await _userIdentityIntegrationService.GetByIdAsync(userId, cancellationToken);
            if (user is not null)
                resolved[userId] = user;
        }

        return resolved;
    }

    private static string? FormatDisplayName(IntegrationUserInfo? user)
    {
        if (user is null)
            return null;

        var fullName = $"{user.FirstName} {user.LastName}".Trim();
        return string.IsNullOrWhiteSpace(fullName) ? user.Email : fullName;
    }
}
