using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Notifications.Application.ReadStores;
using SharedKernel.Interfaces;

namespace Notifications.Application.Queries.GetUnreadCount;

internal sealed class GetUnreadCountQueryHandler : IQueryHandler<GetUnreadCountQuery, Result<int>>
{
    private readonly INotificationReadStore _readStore;
    private readonly ICurrentUserService _currentUserService;

    public GetUnreadCountQueryHandler(
        INotificationReadStore readStore,
        ICurrentUserService currentUserService)
    {
        _readStore = readStore;
        _currentUserService = currentUserService;
    }

    public async Task<Result<int>> Handle(GetUnreadCountQuery request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<int>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var count = await _readStore.GetUnreadCountAsync(currentUserId, cancellationToken);

        return Result<int>.Success(count);
    }
}
