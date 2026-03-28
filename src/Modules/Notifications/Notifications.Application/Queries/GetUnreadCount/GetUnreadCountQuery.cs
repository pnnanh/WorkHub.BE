using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Notifications.Application.Queries.GetUnreadCount;

public sealed record GetUnreadCountQuery : IQuery<Result<int>>;
