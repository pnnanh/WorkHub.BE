using System.Text.Json;
using BuildingBlocks.ScheduledJobs;
using BuildingBlocks.Results;
using Infrastructure.Email;
using Microsoft.Extensions.Logging;

namespace WorkHub.OutboxWorker.Handlers;

/// <summary>
/// Payload for meeting reminder jobs
/// </summary>
public sealed record MeetingReminderPayload(
    Guid MeetingId,
    Guid UserId,
    string UserEmail,
    string MeetingTitle,
    DateTime StartTime,
    string? Location,
    string? MeetingUrl);

/// <summary>
/// Handler for meeting reminder scheduled jobs
/// </summary>
public sealed class MeetingReminderHandler : IScheduledJobHandler
{
    private readonly IEmailService _emailService;
    private readonly ILogger<MeetingReminderHandler> _logger;

    public string JobType => JobTypes.MeetingReminder;

    public MeetingReminderHandler(
        IEmailService emailService,
        ILogger<MeetingReminderHandler> logger)
    {
        _emailService = emailService;
        _logger = logger;
    }

    public async Task HandleAsync(ScheduledJob job, CancellationToken cancellationToken = default)
    {
        var payload = JsonSerializer.Deserialize<MeetingReminderPayload>(job.Payload);
        if (payload == null)
        {
            throw new InvalidOperationException(ErrorCodes.GeneralBadRequest);
        }

        _logger.LogInformation(
            "Sending meeting reminder for meeting {MeetingId} to user {UserId}",
            payload.MeetingId, payload.UserId);

        var emailMessage = new EmailMessage
        {
            To = payload.UserEmail,
            Subject = $"Reminder: '{payload.MeetingTitle}' starts soon",
            Body = BuildMeetingReminderBody(payload),
            IsHtml = true
        };

        var result = await _emailService.SendEmailAsync(emailMessage, cancellationToken);

        if (!result.Success)
        {
            _logger.LogWarning(
                "Meeting reminder email failed for meeting {MeetingId}: {Error}",
                payload.MeetingId,
                result.ErrorMessage);
            throw new InvalidOperationException(ErrorCodes.GeneralServiceUnavailable);
        }

        _logger.LogDebug("Successfully sent meeting reminder for meeting {MeetingId}", payload.MeetingId);
    }

    private static string BuildMeetingReminderBody(MeetingReminderPayload payload)
    {
        var locationHtml = !string.IsNullOrEmpty(payload.Location)
            ? $"<p><strong>Location:</strong> {payload.Location}</p>"
            : "";

        var joinButtonHtml = !string.IsNullOrEmpty(payload.MeetingUrl)
            ? $"<a href='{payload.MeetingUrl}' style='display: inline-block; background-color: #28a745; color: white; padding: 10px 20px; text-decoration: none; border-radius: 5px; margin-top: 15px;'>Join Meeting</a>"
            : "";

        return $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background-color: #28a745; color: white; padding: 20px; text-align: center; }}
        .content {{ padding: 20px; background-color: #f9f9f9; }}
        .footer {{ text-align: center; padding: 20px; color: #666; font-size: 12px; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Meeting Reminder</h1>
        </div>
        <div class='content'>
            <h2>Your meeting starts soon!</h2>
            <p><strong>Meeting:</strong> {payload.MeetingTitle}</p>
            <p><strong>Start Time:</strong> {payload.StartTime:MMMM dd, yyyy 'at' hh:mm tt}</p>
            {locationHtml}
            <p>Please make sure you're prepared and ready to join.</p>
            {joinButtonHtml}
        </div>
        <div class='footer'>
            <p>This is an automated reminder from WorkHub.</p>
        </div>
    </div>
</body>
</html>";
    }
}
