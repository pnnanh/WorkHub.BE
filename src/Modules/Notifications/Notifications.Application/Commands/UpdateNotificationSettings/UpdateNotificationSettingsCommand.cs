using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Notifications.Application.Commands.UpdateNotificationSettings;

public sealed record UpdateNotificationSettingsCommand(
    Guid UserId,
    bool EmailNotifications,
    bool PushNotifications,
    bool TaskAssignments,
    bool MeetingInvites,
    bool Comments,
    bool Mentions
) : ICommand<Result>;
