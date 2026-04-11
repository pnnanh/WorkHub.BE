using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Caching;

namespace Notifications.Application.Queries.GetUnreadCount;

public sealed record GetUnreadCountQuery(Guid UserId) : IQuery<Result<int>>, ICachedQuery
{
    public string CacheKey => CacheKeys.UnreadNotificationCount(UserId);
    public TimeSpan TimeToLive => CacheKeys.TTL.VeryShort;
}
