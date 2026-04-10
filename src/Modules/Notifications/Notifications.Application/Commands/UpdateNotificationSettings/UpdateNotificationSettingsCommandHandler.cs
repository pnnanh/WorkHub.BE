using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Notifications.Application.Queries.GetNotificationSettings;
using Notifications.Application.ReadStores;
using SharedKernel.Interfaces;

namespace Notifications.Application.Commands.UpdateNotificationSettings;

internal sealed class UpdateNotificationSettingsCommandHandler : ICommandHandler<UpdateNotificationSettingsCommand, Result>
{
    private readonly INotificationSettingsStore _settingsStore;
    private readonly ICurrentUserService _currentUserService;

    public UpdateNotificationSettingsCommandHandler(
        INotificationSettingsStore settingsStore,
        ICurrentUserService currentUserService)
    {
        _settingsStore = settingsStore;
        _currentUserService = currentUserService;
    }

    public async Task<Result> Handle(UpdateNotificationSettingsCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        if (currentUserId != request.UserId)
            return Result.Failure(Error.Forbidden(ErrorCodes.NotificationNotFound, "Notification settings not found"));

        var settings = new NotificationSettingsDto(
            UserId: request.UserId,
            EmailNotifications: request.EmailNotifications,
            PushNotifications: request.PushNotifications,
            TaskAssignments: request.TaskAssignments,
            MeetingInvites: request.MeetingInvites,
            Comments: request.Comments,
            Mentions: request.Mentions);

        await _settingsStore.SetAsync(settings, cancellationToken);

        return Result.Success();
    }
}
