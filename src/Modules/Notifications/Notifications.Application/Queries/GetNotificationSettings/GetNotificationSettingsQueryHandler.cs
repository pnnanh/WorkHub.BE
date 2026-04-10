using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Notifications.Application.ReadStores;
using SharedKernel.Interfaces;

namespace Notifications.Application.Queries.GetNotificationSettings;

internal sealed class GetNotificationSettingsQueryHandler : IQueryHandler<GetNotificationSettingsQuery, Result<NotificationSettingsDto>>
{
    private readonly INotificationSettingsStore _settingsStore;
    private readonly ICurrentUserService _currentUserService;

    public GetNotificationSettingsQueryHandler(
        INotificationSettingsStore settingsStore,
        ICurrentUserService currentUserService)
    {
        _settingsStore = settingsStore;
        _currentUserService = currentUserService;
    }

    public async Task<Result<NotificationSettingsDto>> Handle(GetNotificationSettingsQuery request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<NotificationSettingsDto>.Failure(
                Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        if (currentUserId != request.UserId)
            return Result<NotificationSettingsDto>.Failure(
                Error.Forbidden(ErrorCodes.NotificationNotFound, "Notification settings not found"));

        var settings = await _settingsStore.GetAsync(request.UserId, cancellationToken);

        return Result<NotificationSettingsDto>.Success(settings);
    }
}
