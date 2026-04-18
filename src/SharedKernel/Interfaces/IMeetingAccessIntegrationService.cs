namespace SharedKernel.Interfaces;

public interface IMeetingAccessIntegrationService
{
    Task<bool> IsUserAttendeeAsync(Guid meetingId, Guid userId, CancellationToken cancellationToken);
}
