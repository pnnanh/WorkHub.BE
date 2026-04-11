using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Queries.GetNotifications;

public sealed record GetNotificationsQuery(
    bool OnlyUnread,
    NotificationType? Type,
    int PageSize,
    int PageNumber) : IQuery<Result<List<NotificationDto>>>;
