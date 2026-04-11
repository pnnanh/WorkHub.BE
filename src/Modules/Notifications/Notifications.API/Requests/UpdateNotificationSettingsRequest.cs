namespace Notifications.API.Requests;

public sealed record UpdateNotificationSettingsRequest(
    Guid? UserId,
    bool EmailNotifications,
    bool PushNotifications,
    bool TaskAssignments,
    bool MeetingInvites,
    bool Comments,
    bool Mentions
);
