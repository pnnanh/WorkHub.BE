using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Notifications.Application.Queries.GetNotificationSettings;

internal sealed class GetNotificationSettingsQueryHandler : IQueryHandler<GetNotificationSettingsQuery, Result<NotificationSettingsDto>>
{
    public Task<Result<NotificationSettingsDto>> Handle(GetNotificationSettingsQuery request, CancellationToken cancellationToken)
    {
        // Placeholder: Would fetch notification settings from database
        // For now, return default settings
        var dto = new NotificationSettingsDto(
            request.UserId,
            true,  // EmailNotifications
            true,  // PushNotifications
            true,  // TaskAssignments
            true,  // MeetingInvites
            true,  // Comments
            true   // Mentions
        );

        return Task.FromResult(Result<NotificationSettingsDto>.Success(dto));
    }
}
