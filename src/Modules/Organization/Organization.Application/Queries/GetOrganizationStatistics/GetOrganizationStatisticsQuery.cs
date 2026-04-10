using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Organization.Application.Queries.GetOrganizationStatistics;

public sealed record GetOrganizationStatisticsQuery(Guid OrganizationId) : IQuery<Result<OrganizationStatisticsDto>>;

public sealed record OrganizationStatisticsDto(
    int TotalMembers,
    int ActiveMembers,
    int TotalTeams,
    int PendingInvitations,
    int TotalTasks,
    int CompletedTasks,
    int TotalMeetings
);
