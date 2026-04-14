namespace SharedKernel.Interfaces;

public interface IUserScheduleLockService
{
    Task<IAsyncDisposable?> TryAcquireAsync(
        Guid userId,
        TimeSpan ttl,
        CancellationToken cancellationToken = default);
}
