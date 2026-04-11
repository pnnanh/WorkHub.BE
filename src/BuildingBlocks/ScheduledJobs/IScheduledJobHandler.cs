namespace BuildingBlocks.ScheduledJobs;

/// <summary>
/// Interface for handling scheduled jobs
/// </summary>
public interface IScheduledJobHandler
{
    /// <summary>
    /// Job type this handler can process
    /// </summary>
    string JobType { get; }

    /// <summary>
    /// Process the scheduled job
    /// </summary>
    Task HandleAsync(ScheduledJob job, CancellationToken cancellationToken = default);
}

/// <summary>
/// Well-known job type constants
/// </summary>
public static class JobTypes
{
    public const string TaskReminder = "task.reminder";
    public const string MeetingReminder = "meeting.reminder";
    public const string EmailNotification = "email.notification";
    public const string PushNotification = "push.notification";
    public const string DataExport = "data.export";
    public const string ReportGeneration = "report.generation";
    public const string NotificationCleanup = "notification.cleanup";
}
