using Infrastructure.Email;
using Microsoft.Extensions.Logging;

namespace WorkHub.OutboxWorker.Services;

public sealed class ReminderService : IReminderService
{
    private readonly ILogger<ReminderService> _logger;
    private readonly IEmailService _emailService;

    public ReminderService(
        ILogger<ReminderService> logger,
        IEmailService emailService)
    {
        _logger = logger;
        _emailService = emailService;
    }

    public async Task ProcessDueTaskRemindersAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        
        _logger.LogInformation("Checking for due task reminders at {Time}", now);
        
        try
        {
            // TODO: Implementation steps:
            // 1. Query Tasks module for tasks with ReminderAt <= now AND ReminderSent = false
            // 2. For each task:
            //    - Create notification for assignee
            //    - Send email notification
            //    - Mark reminder as sent
            
            // EXAMPLE: Send email using template
            // var model = new
            // {
            //     AssigneeName = "John Doe",
            //     TaskTitle = task.Title,
            //     DueDate = task.DueDate.ToString("MMM dd, yyyy"),
            //     Priority = task.Priority.ToString(),
            //     TaskDescription = task.Description,
            //     TaskUrl = $"https://workhub.com/tasks/{task.Id}"
            // };
            //
            // await _emailService.SendTemplateEmailAsync(
            //     assigneeEmail,
            //     "TaskReminder",
            //     model,
            //     cancellationToken);
            
            _logger.LogDebug("Task reminder check complete - email service ready");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing task reminders");
            throw;
        }
        
        await Task.CompletedTask;
    }

    public async Task ProcessDueMeetingRemindersAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var reminderWindow = now.AddMinutes(15); // Remind 15 minutes before meeting
        
        _logger.LogInformation("Checking for meeting reminders between {Now} and {Window}", now, reminderWindow);
        
        try
        {
            // TODO: Implementation steps:
            // 1. Query Meetings module for meetings where:
            //    - StartTime between now and now+15min
            //    - Status = Scheduled
            //    - ReminderSent = false
            // 2. For each meeting:
            //    - Create notification for all attendees
            //    - Send email to attendees
            //    - Mark reminder as sent
            
            // EXAMPLE: Send email using template
            // foreach (var attendee in meeting.Attendees)
            // {
            //     var model = new
            //     {
            //         AttendeeName = attendee.Name,
            //         MeetingTitle = meeting.Title,
            //         StartTime = meeting.StartTime.ToString("MMM dd, yyyy h:mm tt"),
            //         Duration = $"{(meeting.EndTime - meeting.StartTime).TotalMinutes} minutes",
            //         Location = meeting.Location ?? "Online",
            //         MeetingDescription = meeting.Description,
            //         MeetingUrl = meeting.MeetingUrl ?? $"https://workhub.com/meetings/{meeting.Id}"
            //     };
            //
            //     await _emailService.SendTemplateEmailAsync(
            //         attendee.Email,
            //         "MeetingReminder",
            //         model,
            //         cancellationToken);
            // }
            
            _logger.LogDebug("Meeting reminder check complete - email service ready");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing meeting reminders");
            throw;
        }
        
        await Task.CompletedTask;
    }
}
