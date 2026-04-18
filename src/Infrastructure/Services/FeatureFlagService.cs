using System.Collections.Concurrent;
using Microsoft.Extensions.Configuration;
using SharedKernel.Interfaces;

namespace Infrastructure.Services;

internal sealed class FeatureFlagService : IFeatureFlagService
{
    private readonly ConcurrentDictionary<string, bool> _flags;

    public FeatureFlagService(IConfiguration configuration)
    {
        var configured = configuration
            .GetSection("FeatureFlags")
            .Get<Dictionary<string, bool>>()
            ?? new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        _flags = new ConcurrentDictionary<string, bool>(configured, StringComparer.OrdinalIgnoreCase);
    }

    public Task<bool> IsEnabledAsync(string featureName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(featureName))
        {
            return Task.FromResult(false);
        }

        return Task.FromResult(_flags.TryGetValue(featureName, out var enabled) && enabled);
    }

    public Task<IReadOnlyDictionary<string, bool>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyDictionary<string, bool> snapshot = _flags.ToDictionary(k => k.Key, v => v.Value, StringComparer.OrdinalIgnoreCase);
        return Task.FromResult(snapshot);
    }

    public Task SetAsync(string featureName, bool isEnabled, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(featureName))
        {
            return Task.CompletedTask;
        }

        _flags[featureName.Trim()] = isEnabled;
        return Task.CompletedTask;
    }
}
