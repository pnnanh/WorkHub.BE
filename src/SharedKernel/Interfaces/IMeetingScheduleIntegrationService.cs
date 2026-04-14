namespace SharedKernel.Interfaces;

public interface IMeetingScheduleIntegrationService
{
    Task<bool> HasOverlapAsync(
        Guid userId,
        DateTime startTime,
        DateTime endTime,
        Guid? excludeMeetingId = null,
        CancellationToken cancellationToken = default);
}
