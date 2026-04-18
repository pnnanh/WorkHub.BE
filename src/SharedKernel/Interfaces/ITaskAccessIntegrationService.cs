namespace SharedKernel.Interfaces;

public interface ITaskAccessIntegrationService
{
    Task<bool> CanUserAccessTaskAsync(Guid taskId, Guid userId, CancellationToken cancellationToken);
}
