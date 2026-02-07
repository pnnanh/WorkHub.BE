namespace Infrastructure.Email.Templates;

/// <summary>
/// Base template data with common properties
/// </summary>
public abstract class BaseTemplateData
{
    public string AppName { get; init; } = "WorkHub";
    public string AppUrl { get; init; } = string.Empty;
    public string SupportEmail { get; init; } = "support@workhub.com";
    public int Year { get; init; } = DateTime.UtcNow.Year;
}

/// <summary>
/// Password reset email template data
/// </summary>
public sealed class PasswordResetTemplateData : BaseTemplateData
{
    public string UserName { get; init; } = string.Empty;
    public string ResetToken { get; init; } = string.Empty;
    public string ResetUrl { get; init; } = string.Empty;
    public DateTime ExpiresAt { get; init; }
    public string ExpiresInMinutes { get; init; } = string.Empty;
}

/// <summary>
/// Welcome email template data
/// </summary>
public sealed class WelcomeEmailTemplateData : BaseTemplateData
{
    public string UserName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string VerificationUrl { get; init; } = string.Empty;
}

/// <summary>
/// Email verification template data
/// </summary>
public sealed class EmailVerificationTemplateData : BaseTemplateData
{
    public string UserName { get; init; } = string.Empty;
    public string VerificationUrl { get; init; } = string.Empty;
    public string VerificationToken { get; init; } = string.Empty;
}

/// <summary>
/// Password changed notification template data
/// </summary>
public sealed class PasswordChangedTemplateData : BaseTemplateData
{
    public string UserName { get; init; } = string.Empty;
    public DateTime ChangedAt { get; init; }
    public string IpAddress { get; init; } = string.Empty;
    public string Device { get; init; } = string.Empty;
}

/// <summary>
/// Task assigned notification template data
/// </summary>
public sealed class TaskAssignedTemplateData : BaseTemplateData
{
    public string AssigneeName { get; init; } = string.Empty;
    public string TaskTitle { get; init; } = string.Empty;
    public string TaskDescription { get; init; } = string.Empty;
    public string TaskUrl { get; init; } = string.Empty;
    public string Priority { get; init; } = string.Empty;
    public DateTime? DueDate { get; init; }
    public string AssignedBy { get; init; } = string.Empty;
}

/// <summary>
/// Task due soon reminder template data
/// </summary>
public sealed class TaskDueSoonTemplateData : BaseTemplateData
{
    public string UserName { get; init; } = string.Empty;
    public string TaskTitle { get; init; } = string.Empty;
    public string TaskUrl { get; init; } = string.Empty;
    public DateTime DueDate { get; init; }
    public string DueInHours { get; init; } = string.Empty;
}

/// <summary>
/// Meeting invitation template data
/// </summary>
public sealed class MeetingInvitationTemplateData : BaseTemplateData
{
    public string AttendeeName { get; init; } = string.Empty;
    public string MeetingTitle { get; init; } = string.Empty;
    public string MeetingDescription { get; init; } = string.Empty;
    public DateTime StartTime { get; init; }
    public DateTime EndTime { get; init; }
    public string Location { get; init; } = string.Empty;
    public string MeetingUrl { get; init; } = string.Empty;
    public string Organizer { get; init; } = string.Empty;
    public List<string> Attendees { get; init; } = new();
}

/// <summary>
/// Meeting reminder template data
/// </summary>
public sealed class MeetingReminderTemplateData : BaseTemplateData
{
    public string UserName { get; init; } = string.Empty;
    public string MeetingTitle { get; init; } = string.Empty;
    public DateTime StartTime { get; init; }
    public string StartsInMinutes { get; init; } = string.Empty;
    public string MeetingUrl { get; init; } = string.Empty;
    public string Location { get; init; } = string.Empty;
}

/// <summary>
/// Team invitation template data
/// </summary>
public sealed class TeamInvitationTemplateData : BaseTemplateData
{
    public string InviteeName { get; init; } = string.Empty;
    public string TeamName { get; init; } = string.Empty;
    public string OrganizationName { get; init; } = string.Empty;
    public string InvitedBy { get; init; } = string.Empty;
    public string AcceptUrl { get; init; } = string.Empty;
}

/// <summary>
/// Organization invitation template data
/// </summary>
public sealed class OrganizationInvitationTemplateData : BaseTemplateData
{
    public string InviteeName { get; init; } = string.Empty;
    public string OrganizationName { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public string InvitedBy { get; init; } = string.Empty;
    public string AcceptUrl { get; init; } = string.Empty;
}

/// <summary>
/// Generic notification template data
/// </summary>
public sealed class GenericNotificationTemplateData : BaseTemplateData
{
    public string UserName { get; init; } = string.Empty;
    public string Subject { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string ActionText { get; init; } = string.Empty;
    public string ActionUrl { get; init; } = string.Empty;
}
