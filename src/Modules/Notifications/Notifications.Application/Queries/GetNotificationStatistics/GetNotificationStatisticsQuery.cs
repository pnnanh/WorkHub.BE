using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Notifications.Application.Queries.GetNotificationStatistics;

public sealed record GetNotificationStatisticsQuery(Guid UserId) : IQuery<Result<NotificationStatisticsDto>>;

public sealed record NotificationStatisticsDto(
    int TotalNotifications,
    int UnreadNotifications,
    int ReadNotifications,
    int TodayNotifications,
    Dictionary<string, int> NotificationsByType
);
