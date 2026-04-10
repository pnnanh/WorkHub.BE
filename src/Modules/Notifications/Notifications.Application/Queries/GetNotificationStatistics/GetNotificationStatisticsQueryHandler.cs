using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Notifications.Application.ReadStores;
using SharedKernel.Interfaces;

namespace Notifications.Application.Queries.GetNotificationStatistics;

public sealed class GetNotificationStatisticsQueryHandler : IQueryHandler<GetNotificationStatisticsQuery, Result<NotificationStatisticsDto>>
{
    private readonly INotificationReadStore _readStore;
    private readonly ICurrentUserService _currentUserService;

    public GetNotificationStatisticsQueryHandler(
        INotificationReadStore readStore,
        ICurrentUserService currentUserService)
    {
        _readStore = readStore;
        _currentUserService = currentUserService;
    }

    public async Task<Result<NotificationStatisticsDto>> Handle(GetNotificationStatisticsQuery request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<NotificationStatisticsDto>.Failure(
                Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        if (currentUserId != request.UserId)
            return Result<NotificationStatisticsDto>.Failure(
                Error.Forbidden(ErrorCodes.NotificationNotFound, "Notification statistics not found"));

        var statistics = await _readStore.GetStatisticsAsync(request.UserId, cancellationToken);

        return Result<NotificationStatisticsDto>.Success(statistics);
    }
}
