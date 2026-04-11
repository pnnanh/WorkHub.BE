namespace SharedKernel.Domain.Enums;

public enum NotificationType
{
    TaskAssigned = 0,
    TaskStatusChanged = 1,
    TaskCommentAdded = 2,
    MeetingScheduled = 3,
    MeetingRescheduled = 4,
    MeetingReminder = 5,
    MeetingStarted = 6,
    TeamInvitation = 7,
    OrganizationInvitation = 8,
    Mention = 9,
    PasswordReset = 10,
    EmailVerification = 11,
    MessageReceived = 12,
    FileUploaded = 13,
    System = 99
}
