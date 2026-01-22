using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Tasks.Application.ReadStores;

namespace Tasks.Application.Queries.GetTaskStatistics;

public sealed record GetTaskStatisticsQuery(
    Guid OrganizationId,
    Guid? TeamId
) : IQuery<Result<TaskStatisticsDto>>;
