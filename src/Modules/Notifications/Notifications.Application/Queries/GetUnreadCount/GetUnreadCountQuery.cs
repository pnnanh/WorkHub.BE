using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Notifications.Application.Queries.GetUnreadCount;

public sealed record GetUnreadCountQuery : IQuery<Result<int>>;
