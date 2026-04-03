using System.Text.Json;
using BuildingBlocks.ScheduledJobs;
using BuildingBlocks.Results;
using Infrastructure.Email;
using Microsoft.Extensions.Logging;

namespace WorkHub.OutboxWorker.Handlers;

/// <summary>
/// Payload for task reminder jobs
/// </summary>
public sealed record TaskReminderPayload(
    Guid TaskId,
    Guid UserId,
    string UserEmail,
    string TaskTitle,
    DateTime DueDate);

/// <summary>
/// Handler for task reminder scheduled jobs
/// </summary>
public sealed class TaskReminderHandler : IScheduledJobHandler
{
    private readonly IEmailService _emailService;
    private readonly ILogger<TaskReminderHandler> _logger;

    public string JobType => JobTypes.TaskReminder;

    public TaskReminderHandler(
        IEmailService emailService,
        ILogger<TaskReminderHandler> logger)
    {
        _emailService = emailService;
        _logger = logger;
    }

    public async Task HandleAsync(ScheduledJob job, CancellationToken cancellationToken = default)
    {
        var payload = JsonSerializer.Deserialize<TaskReminderPayload>(job.Payload);
        if (payload == null)
        {
            throw new InvalidOperationException(ErrorCodes.GeneralBadRequest);
        }

        _logger.LogInformation(
            "Sending task reminder for task {TaskId} to user {UserId}",
            payload.TaskId, payload.UserId);

        var emailMessage = new EmailMessage
        {
            To = payload.UserEmail,
            Subject = $"Reminder: Task '{payload.TaskTitle}' is due soon",
            Body = BuildReminderEmailBody(payload),
            IsHtml = true
        };

        var result = await _emailService.SendEmailAsync(emailMessage, cancellationToken);

        if (!result.Success)
        {
            _logger.LogWarning(
                "Task reminder email failed for task {TaskId}: {Error}",
                payload.TaskId,
                result.ErrorMessage);
            throw new InvalidOperationException(ErrorCodes.GeneralServiceUnavailable);
        }

        _logger.LogDebug("Successfully sent task reminder for task {TaskId}", payload.TaskId);
    }

    private static string BuildReminderEmailBody(TaskReminderPayload payload)
    {
        return $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background-color: #4A90D9; color: white; padding: 20px; text-align: center; }}
        .content {{ padding: 20px; background-color: #f9f9f9; }}
        .footer {{ text-align: center; padding: 20px; color: #666; font-size: 12px; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Task Reminder</h1>
        </div>
        <div class='content'>
            <h2>Your task is due soon!</h2>
            <p><strong>Task:</strong> {payload.TaskTitle}</p>
            <p><strong>Due Date:</strong> {payload.DueDate:MMMM dd, yyyy 'at' hh:mm tt}</p>
            <p>Please make sure to complete this task before the deadline.</p>
        </div>
        <div class='footer'>
            <p>This is an automated reminder from WorkHub.</p>
        </div>
    </div>
</body>
</html>";
    }
}
