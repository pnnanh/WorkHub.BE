using Microsoft.EntityFrameworkCore;
using Teams.Application.Queries.GetTeamStatistics;
using Teams.Application.ReadStores;
using Teams.Infrastructure.EF;

namespace Teams.Infrastructure.ReadStores;

public sealed class TeamReadStore : ITeamReadStore
{
    private readonly TeamsDbContext _context;

    public TeamReadStore(TeamsDbContext context)
    {
        _context = context;
    }

    public async Task<TeamStatisticsDto> GetTeamStatisticsAsync(Guid teamId, CancellationToken cancellationToken)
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
