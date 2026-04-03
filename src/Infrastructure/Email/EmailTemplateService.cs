using Microsoft.Extensions.Logging;
using BuildingBlocks.Results;
using System.Text;

namespace Infrastructure.Email;

/// <summary>
/// Simple template service using string replacement.
/// For production, consider using Razor Pages, Scriban, or Liquid templates.
/// </summary>
public sealed class EmailTemplateService : IEmailTemplateService
{
    private readonly ILogger<EmailTemplateService> _logger;
    private readonly Dictionary<string, string> _templates;

    public EmailTemplateService(ILogger<EmailTemplateService> logger)
    {
        _logger = logger;
        _templates = LoadTemplates();
    }

    public Task<string> RenderTemplateAsync<TModel>(
        string templateName,
        TModel model,
        CancellationToken cancellationToken = default) where TModel : class
    {
        if (!_templates.TryGetValue(templateName, out var template))
        {
            _logger.LogWarning("Template {TemplateName} not found", templateName);
            throw new InvalidOperationException(ErrorCodes.EmailTemplateNotFound);
        }

        var rendered = ReplaceTokens(template, model);
        return Task.FromResult(rendered);
    }

    public bool TemplateExists(string templateName)
    {
        return _templates.ContainsKey(templateName);
    }

    private static string ReplaceTokens<TModel>(string template, TModel model) where TModel : class
    {
        var result = template;
        var properties = typeof(TModel).GetProperties();

        foreach (var prop in properties)
        {
            var value = prop.GetValue(model)?.ToString() ?? string.Empty;
            result = result.Replace($"{{{{{prop.Name}}}}}", value);
        }

        return result;
    }

    private static Dictionary<string, string> LoadTemplates()
    {
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // Welcome Email
            ["WelcomeEmail"] = @"
<!DOCTYPE html>
<html>
<head>
    <style>
        body { font-family: Arial, sans-serif; line-height: 1.6; color: #333; }
        .container { max-width: 600px; margin: 0 auto; padding: 20px; }
        .header { background: #4F46E5; color: white; padding: 20px; text-align: center; }
        .content { padding: 20px; background: #f9fafb; }
        .button { background: #4F46E5; color: white; padding: 12px 24px; text-decoration: none; border-radius: 6px; display: inline-block; margin: 20px 0; }
        .footer { text-align: center; padding: 20px; font-size: 12px; color: #666; }
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Welcome to WorkHub!</h1>
        </div>
        <div class='content'>
            <p>Hi {{UserName}},</p>
            <p>Welcome to WorkHub! We're excited to have you on board.</p>
            <p>Your account has been successfully created. You can now start collaborating with your team.</p>
            <a href='{{LoginUrl}}' class='button'>Get Started</a>
            <p>If you have any questions, feel free to reach out to our support team.</p>
        </div>
        <div class='footer'>
            <p>&copy; 2025 WorkHub. All rights reserved.</p>
        </div>
    </div>
</body>
</html>",

            // Task Reminder
            ["TaskReminder"] = @"
<!DOCTYPE html>
<html>
<head>
    <style>
        body { font-family: Arial, sans-serif; line-height: 1.6; color: #333; }
        .container { max-width: 600px; margin: 0 auto; padding: 20px; }
        .header { background: #10B981; color: white; padding: 20px; text-align: center; }
        .content { padding: 20px; background: #f9fafb; }
        .task-box { background: white; border-left: 4px solid #10B981; padding: 15px; margin: 20px 0; }
        .button { background: #10B981; color: white; padding: 12px 24px; text-decoration: none; border-radius: 6px; display: inline-block; margin: 20px 0; }
        .footer { text-align: center; padding: 20px; font-size: 12px; color: #666; }
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>?? Task Reminder</h1>
        </div>
        <div class='content'>
            <p>Hi {{AssigneeName}},</p>
            <p>This is a reminder about your upcoming task:</p>
            <div class='task-box'>
                <h3>{{TaskTitle}}</h3>
                <p><strong>Due Date:</strong> {{DueDate}}</p>
                <p><strong>Priority:</strong> {{Priority}}</p>
                <p>{{TaskDescription}}</p>
            </div>
            <a href='{{TaskUrl}}' class='button'>View Task</a>
        </div>
        <div class='footer'>
            <p>&copy; 2025 WorkHub. All rights reserved.</p>
        </div>
    </div>
</body>
</html>",

            // Meeting Reminder
            ["MeetingReminder"] = @"
<!DOCTYPE html>
<html>
<head>
    <style>
        body { font-family: Arial, sans-serif; line-height: 1.6; color: #333; }
        .container { max-width: 600px; margin: 0 auto; padding: 20px; }
        .header { background: #6366F1; color: white; padding: 20px; text-align: center; }
        .content { padding: 20px; background: #f9fafb; }
        .meeting-box { background: white; border-left: 4px solid #6366F1; padding: 15px; margin: 20px 0; }
        .button { background: #6366F1; color: white; padding: 12px 24px; text-decoration: none; border-radius: 6px; display: inline-block; margin: 20px 0; }
        .footer { text-align: center; padding: 20px; font-size: 12px; color: #666; }
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>?? Meeting Reminder</h1>
        </div>
        <div class='content'>
            <p>Hi {{AttendeeName}},</p>
            <p>Your meeting is starting soon:</p>
            <div class='meeting-box'>
                <h3>{{MeetingTitle}}</h3>
                <p><strong>Start Time:</strong> {{StartTime}}</p>
                <p><strong>Duration:</strong> {{Duration}}</p>
                <p><strong>Location:</strong> {{Location}}</p>
                <p>{{MeetingDescription}}</p>
            </div>
            <a href='{{MeetingUrl}}' class='button'>Join Meeting</a>
        </div>
        <div class='footer'>
            <p>&copy; 2025 WorkHub. All rights reserved.</p>
        </div>
    </div>
</body>
</html>",

            // Team Invitation
            ["TeamInvitation"] = @"
<!DOCTYPE html>
<html>
<head>
    <style>
        body { font-family: Arial, sans-serif; line-height: 1.6; color: #333; }
        .container { max-width: 600px; margin: 0 auto; padding: 20px; }
        .header { background: #F59E0B; color: white; padding: 20px; text-align: center; }
        .content { padding: 20px; background: #f9fafb; }
        .button { background: #F59E0B; color: white; padding: 12px 24px; text-decoration: none; border-radius: 6px; display: inline-block; margin: 20px 0; }
        .footer { text-align: center; padding: 20px; font-size: 12px; color: #666; }
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>?? Team Invitation</h1>
        </div>
        <div class='content'>
            <p>Hi {{InviteeName}},</p>
            <p>{{InviterName}} has invited you to join the team <strong>{{TeamName}}</strong> in WorkHub.</p>
            <p>Join your team to start collaborating on projects and tasks.</p>
            <a href='{{InvitationUrl}}' class='button'>Accept Invitation</a>
            <p>This invitation will expire in 7 days.</p>
        </div>
        <div class='footer'>
            <p>&copy; 2025 WorkHub. All rights reserved.</p>
        </div>
    </div>
</body>
</html>",

            // Password Reset
            ["PasswordReset"] = @"
<!DOCTYPE html>
<html>
<head>
    <style>
        body { font-family: Arial, sans-serif; line-height: 1.6; color: #333; }
        .container { max-width: 600px; margin: 0 auto; padding: 20px; }
        .header { background: #EF4444; color: white; padding: 20px; text-align: center; }
        .content { padding: 20px; background: #f9fafb; }
        .button { background: #EF4444; color: white; padding: 12px 24px; text-decoration: none; border-radius: 6px; display: inline-block; margin: 20px 0; }
        .warning { background: #FEF2F2; border-left: 4px solid #EF4444; padding: 15px; margin: 20px 0; }
        .footer { text-align: center; padding: 20px; font-size: 12px; color: #666; }
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>?? Password Reset Request</h1>
        </div>
        <div class='content'>
            <p>Hi {{UserName}},</p>
            <p>We received a request to reset your password for your WorkHub account.</p>
            <a href='{{ResetUrl}}' class='button'>Reset Password</a>
            <p>This link will expire in {{ExpirationMinutes}} minutes.</p>
            <div class='warning'>
                <p><strong>?? Security Notice:</strong></p>
                <p>If you didn't request this password reset, please ignore this email or contact support if you have concerns.</p>
            </div>
        </div>
        <div class='footer'>
            <p>&copy; 2025 WorkHub. All rights reserved.</p>
        </div>
    </div>
</body>
</html>",

            // Organization Invitation
            ["OrganizationInvitation"] = @"
<!DOCTYPE html>
<html>
<head>
    <style>
        body { font-family: Arial, sans-serif; line-height: 1.6; color: #333; }
        .container { max-width: 600px; margin: 0 auto; padding: 20px; }
        .header { background: #8B5CF6; color: white; padding: 20px; text-align: center; }
        .content { padding: 20px; background: #f9fafb; }
        .button { background: #8B5CF6; color: white; padding: 12px 24px; text-decoration: none; border-radius: 6px; display: inline-block; margin: 20px 0; }
        .footer { text-align: center; padding: 20px; font-size: 12px; color: #666; }
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>?? Organization Invitation</h1>
        </div>
        <div class='content'>
            <p>Hi,</p>
            <p>You've been invited to join <strong>{{OrganizationName}}</strong> on WorkHub.</p>
            <p><strong>Role:</strong> {{Role}}</p>
            <p>Join to start collaborating with your organization.</p>
            <a href='{{InvitationUrl}}' class='button'>Accept Invitation</a>
        </div>
        <div class='footer'>
            <p>&copy; 2025 WorkHub. All rights reserved.</p>
        </div>
    </div>
</body>
</html>"
        };
    }
}
