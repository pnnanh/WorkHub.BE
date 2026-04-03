using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Notifications.Application.Queries.GetNotificationStatistics;

public sealed class GetNotificationStatisticsQueryHandler : IQueryHandler<GetNotificationStatisticsQuery, Result<NotificationStatisticsDto>>
{
    public Task<Result<NotificationStatisticsDto>> Handle(GetNotificationStatisticsQuery request, CancellationToken cancellationToken)
    {
        return Task.FromResult(
            Result<NotificationStatisticsDto>.Failure(
                Error.Validation(
                    ErrorCodes.FeatureNotImplemented,
                    "Notification statistics are not implemented yet")));
    }
}
