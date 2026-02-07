namespace Infrastructure.Email;

/// <summary>
/// Email template identifiers
/// Templates are managed in the email service provider (SendGrid, Mailgun, etc.)
/// </summary>
public static class EmailTemplates
{
    // Authentication templates
    public const string WelcomeEmail = "welcome-email";
    public const string PasswordReset = "password-reset";
    public const string EmailVerification = "email-verification";
    public const string PasswordChanged = "password-changed";
    
    // Notification templates
    public const string TaskAssigned = "task-assigned";
    public const string TaskDueSoon = "task-due-soon";
    public const string MeetingInvitation = "meeting-invitation";
    public const string MeetingReminder = "meeting-reminder";
    
    // Team & Organization templates
    public const string TeamInvitation = "team-invitation";
    public const string OrganizationInvitation = "organization-invitation";
    
    // General templates
    public const string GenericNotification = "generic-notification";
}
