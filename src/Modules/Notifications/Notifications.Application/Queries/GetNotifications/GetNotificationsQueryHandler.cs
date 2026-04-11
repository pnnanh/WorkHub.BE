using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Notifications.Application.ReadStores;
using SharedKernel.Interfaces;

namespace Notifications.Application.Queries.GetNotifications;

internal sealed class GetNotificationsQueryHandler
    : IQueryHandler<GetNotificationsQuery, Result<List<NotificationDto>>>
{
    private readonly INotificationReadStore _readStore;
    private readonly ICurrentUserService _currentUserService;

    public GetNotificationsQueryHandler(
        INotificationReadStore readStore,
        ICurrentUserService currentUserService)
    {
        _readStore = readStore;
        _currentUserService = currentUserService;
    }

    public async Task<Result<List<NotificationDto>>> Handle(
        GetNotificationsQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<List<NotificationDto>>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var dtos = await _readStore.GetByUserAsync(
            currentUserId,
            request.OnlyUnread,
            request.Type,
            request.PageSize,
            request.PageNumber,
            cancellationToken);

        return Result<List<NotificationDto>>.Success(dtos);
    }
}
