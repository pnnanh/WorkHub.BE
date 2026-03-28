using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Caching;

namespace Tasks.Application.Queries.GetTaskDetails;

public sealed record GetTaskDetailsQuery(Guid TaskId) 
    : IQuery<Result<TaskDetailsDto>>, ICachedQuery
{
    public string CacheKey => CacheKeys.Task(TaskId);
    public TimeSpan TimeToLive => CacheKeys.TTL.Short;
}
