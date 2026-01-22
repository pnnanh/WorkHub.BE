namespace WorkHub.OutboxWorker.Services;

public interface IReminderService
{
    Task ProcessDueTaskRemindersAsync(CancellationToken cancellationToken);
    Task ProcessDueMeetingRemindersAsync(CancellationToken cancellationToken);
}
