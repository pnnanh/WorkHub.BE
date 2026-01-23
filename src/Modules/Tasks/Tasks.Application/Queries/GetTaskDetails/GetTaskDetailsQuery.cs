using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using SharedKernel.Caching;

namespace Tasks.Application.Queries.GetTaskDetails;

public sealed record GetTaskDetailsQuery(Guid TaskId) 
    : IQuery<Result<TaskDetailsDto>>, ICachedQuery
{
    public string CacheKey => CacheKeyHelper.Task(TaskId);
    public TimeSpan TimeToLive => CacheKeyHelper.TTL.Short;
}
