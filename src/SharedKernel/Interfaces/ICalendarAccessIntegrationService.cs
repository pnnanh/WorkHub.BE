namespace SharedKernel.Interfaces;

public interface ICalendarAccessIntegrationService
{
    Task<bool> IsUserParticipantAsync(Guid eventId, Guid userId, CancellationToken cancellationToken);
}
