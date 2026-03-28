using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Notifications.Application.Queries.GetNotificationSettings;

public sealed record GetNotificationSettingsQuery(Guid UserId) : IQuery<Result<NotificationSettingsDto>>;

public sealed record NotificationSettingsDto(
    Guid UserId,
    bool EmailNotifications,
    bool PushNotifications,
    bool TaskAssignments,
    bool MeetingInvites,
    bool Comments,
    bool Mentions
);
