namespace SharedKernel.Interfaces;

public interface IFeatureFlagService
{
    Task<bool> IsEnabledAsync(string featureName, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<string, bool>> GetAllAsync(CancellationToken cancellationToken = default);

    Task SetAsync(string featureName, bool isEnabled, CancellationToken cancellationToken = default);
}
