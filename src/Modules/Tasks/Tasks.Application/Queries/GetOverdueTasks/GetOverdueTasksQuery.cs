using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Tasks.Application.ReadStores;

namespace Tasks.Application.Queries.GetOverdueTasks;

public sealed record GetOverdueTasksQuery(
    Guid OrganizationId,
    Guid? TeamId,
    Guid? AssigneeId
) : IQuery<Result<List<OverdueTaskDto>>>;
