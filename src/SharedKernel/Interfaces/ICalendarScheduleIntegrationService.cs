namespace SharedKernel.Interfaces;

public interface ICalendarScheduleIntegrationService
{
    Task<bool> HasOverlapAsync(
        Guid userId,
        DateTime startTime,
        DateTime endTime,
        Guid? excludeCalendarEventId = null,
        CancellationToken cancellationToken = default);
}
