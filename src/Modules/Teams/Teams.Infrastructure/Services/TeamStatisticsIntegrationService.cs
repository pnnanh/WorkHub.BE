using Microsoft.EntityFrameworkCore;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;
using Teams.Infrastructure.EF;

namespace Teams.Infrastructure.Services;

public sealed class TeamStatisticsIntegrationService : ITeamStatisticsIntegrationService
{
    private readonly TeamsDbContext _context;

    public TeamStatisticsIntegrationService(TeamsDbContext context)
    {
        _context = context;
    }

    public Task<int> GetActiveTeamsCountByOrganizationAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        return _context.Teams
            .AsNoTracking()
            .CountAsync(t => t.OrganizationId == organizationId && t.Status == TeamStatus.Active, cancellationToken);
    }
}
