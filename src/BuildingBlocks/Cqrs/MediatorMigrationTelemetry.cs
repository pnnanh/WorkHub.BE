using Microsoft.Extensions.Logging;
using System.Threading;

namespace BuildingBlocks.Cqrs;

/// <summary>
/// Default in-process telemetry collector for dual-run parity checks.
/// </summary>
public sealed class MediatorMigrationTelemetry : IMediatorMigrationTelemetry
{
    private readonly ILogger<MediatorMigrationTelemetry> _logger;

    private long _matches;
    private long _mismatches;
    private long _shadowErrors;
    private long _eventsSinceLastSummary;

    public MediatorMigrationTelemetry(ILogger<MediatorMigrationTelemetry> logger)
    {
        _logger = logger;
    }

    public void RecordParityMatch(Type requestType)
    {
        Interlocked.Increment(ref _matches);
        MaybeLogSummary(requestType);
    }

    public void RecordParityMismatch(Type requestType)
    {
        Interlocked.Increment(ref _mismatches);
        MaybeLogSummary(requestType);
    }

    public void RecordShadowExecutionError(Type requestType, Exception exception)
    {
        Interlocked.Increment(ref _shadowErrors);
        _logger.LogWarning(
            exception,
            "Mediator migration shadow execution failed for {RequestType}",
            requestType.FullName);
        MaybeLogSummary(requestType);
    }

    private void MaybeLogSummary(Type requestType)
    {
        var events = Interlocked.Increment(ref _eventsSinceLastSummary);
        if (events < 100)
        {
            return;
        }

        Interlocked.Exchange(ref _eventsSinceLastSummary, 0);

        _logger.LogInformation(
            "Mediator migration parity summary after processing {RequestType}. Matches={Matches}, Mismatches={Mismatches}, ShadowErrors={ShadowErrors}",
            requestType.FullName,
            Interlocked.Read(ref _matches),
            Interlocked.Read(ref _mismatches),
            Interlocked.Read(ref _shadowErrors));
    }
}
