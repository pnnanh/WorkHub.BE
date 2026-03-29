using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace BuildingBlocks.Cqrs;

/// <summary>
/// Executes primary dispatch via adapter and shadows selected requests through the custom sender for parity checks.
/// </summary>
public sealed class DualRunRequestSender : IRequestSender
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    private readonly DefaultRequestSenderAdapter _primary;
    private readonly CustomRequestSender _shadow;
    private readonly MediatorMigrationOptions _options;
    private readonly IMediatorMigrationTelemetry _telemetry;
    private readonly ILogger<DualRunRequestSender> _logger;

    public DualRunRequestSender(
        DefaultRequestSenderAdapter primary,
        CustomRequestSender shadow,
        IOptions<MediatorMigrationOptions> options,
        IMediatorMigrationTelemetry telemetry,
        ILogger<DualRunRequestSender> logger)
    {
        _primary = primary;
        _shadow = shadow;
        _options = options.Value;
        _telemetry = telemetry;
        _logger = logger;
    }

    public Task Send(ICommand command, CancellationToken cancellationToken = default)
    {
        // Avoid duplicate side effects for write operations during migration.
        return _primary.Send(command, cancellationToken);
    }

    public async Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken = default)
    {
        var primaryResult = await _primary.Send(command, cancellationToken);

        if (_options.DualRunCommands)
        {
            await TryShadowCommandAsync(command, primaryResult, cancellationToken);
        }

        return primaryResult;
    }

    public async Task<TResponse> Send<TResponse>(IQuery<TResponse> query, CancellationToken cancellationToken = default)
    {
        var primaryResult = await _primary.Send(query, cancellationToken);
        await TryShadowQueryAsync(query, primaryResult, cancellationToken);
        return primaryResult;
    }

    private async Task TryShadowCommandAsync<TResponse>(
        ICommand<TResponse> command,
        TResponse primaryResult,
        CancellationToken cancellationToken)
    {
        try
        {
            var shadowResult = await _shadow.Send(command, cancellationToken);
            CompareResults(command.GetType(), primaryResult, shadowResult);
        }
        catch (Exception ex)
        {
            _telemetry.RecordShadowExecutionError(command.GetType(), ex);
        }
    }

    private async Task TryShadowQueryAsync<TResponse>(
        IQuery<TResponse> query,
        TResponse primaryResult,
        CancellationToken cancellationToken)
    {
        try
        {
            var shadowResult = await _shadow.Send(query, cancellationToken);
            CompareResults(query.GetType(), primaryResult, shadowResult);
        }
        catch (Exception ex)
        {
            _telemetry.RecordShadowExecutionError(query.GetType(), ex);
        }
    }

    private void CompareResults<TResponse>(Type requestType, TResponse primaryResult, TResponse shadowResult)
    {
        if (!_options.EnableResultComparison)
        {
            return;
        }

        var primaryJson = JsonSerializer.Serialize(primaryResult, _jsonOptions);
        var shadowJson = JsonSerializer.Serialize(shadowResult, _jsonOptions);

        if (string.Equals(primaryJson, shadowJson, StringComparison.Ordinal))
        {
            _telemetry.RecordParityMatch(requestType);
            _logger.LogDebug("Dual-run parity OK for {RequestType}", requestType.FullName);
            return;
        }

        _telemetry.RecordParityMismatch(requestType);
        _logger.LogWarning(
            "Dual-run parity mismatch for {RequestType}. Primary: {PrimaryResult}. Shadow: {ShadowResult}",
            requestType.FullName,
            primaryJson,
            shadowJson);
    }
}
