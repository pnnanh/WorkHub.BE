using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Notifications.Application.Queries.GetNotifications;

public sealed record GetNotificationsQuery(
    bool OnlyUnread,
    int PageSize,
    int PageNumber) : IQuery<Result<List<NotificationDto>>>;
