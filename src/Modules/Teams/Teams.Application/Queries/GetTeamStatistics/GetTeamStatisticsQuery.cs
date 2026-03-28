using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Teams.Application.Queries.GetTeamStatistics;

public sealed record GetTeamStatisticsQuery(Guid TeamId) : IQuery<Result<TeamStatisticsDto>>;

public sealed record TeamStatisticsDto(
    int TotalMembers,
    int ActiveMembers,
    int TotalTasks,
    int CompletedTasks,
    int InProgressTasks,
    int TotalMeetings
);
