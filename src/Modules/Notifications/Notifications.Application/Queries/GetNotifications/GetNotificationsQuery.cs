using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Notifications.Application.Queries.GetNotifications;

public sealed record GetNotificationsQuery(
    bool OnlyUnread,
    int PageSize,
    int PageNumber) : IQuery<Result<List<NotificationDto>>>;
