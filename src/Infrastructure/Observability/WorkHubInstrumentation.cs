using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Infrastructure.Observability;

/// <summary>
/// Centralises all observability instruments for WorkHub using BCL types
/// (System.Diagnostics.Metrics + System.Diagnostics.ActivitySource).
/// Infrastructure carries no direct OpenTelemetry SDK dependency — the OTel SDK
/// registered in WebApi hooks into these instruments automatically via AddMeter / AddSource.
/// </summary>
public sealed class WorkHubInstrumentation : IDisposable
{
    public const string ServiceName = "WorkHub.API";
    public const string MeterName = "WorkHub";

    private readonly Meter _meter;

    /// <summary>Activity source for distributed traces emitted from application code.</summary>
    public static readonly ActivitySource ActivitySource = new(ServiceName, "1.0.0");

    // ── HTTP ─────────────────────────────────────────────────────────────────────
    public readonly Counter<long> HttpRequestTotal;
    public readonly Histogram<double> HttpRequestDurationMs;

    // ── Cache ─────────────────────────────────────────────────────────────────────
    public readonly Counter<long> CacheHitTotal;
    public readonly Counter<long> CacheMissTotal;

    // ── Email ─────────────────────────────────────────────────────────────────────
    public readonly Counter<long> EmailSentTotal;
    public readonly Counter<long> EmailFailedTotal;

    // ── Background jobs ───────────────────────────────────────────────────────────
    public readonly Histogram<double> BackgroundJobDurationMs;

    // ── Outbox ─────────────────────────────────────────────────────────────────────
    public readonly ObservableGauge<long> OutboxUnprocessedGauge;
    public readonly ObservableGauge<long> OutboxDeadLetterGauge;

    public WorkHubInstrumentation()
    {
        _meter = new Meter(MeterName, "1.0.0");

        HttpRequestTotal = _meter.CreateCounter<long>(
            "workhub.http.requests",
            unit: "{requests}",
            description: "Total HTTP requests processed by WorkHub");

        HttpRequestDurationMs = _meter.CreateHistogram<double>(
            "workhub.http.request.duration",
            unit: "ms",
            description: "HTTP request processing duration");

        CacheHitTotal = _meter.CreateCounter<long>(
            "workhub.cache.hits",
            unit: "{hits}",
            description: "Number of cache hits");

        CacheMissTotal = _meter.CreateCounter<long>(
            "workhub.cache.misses",
            unit: "{misses}",
            description: "Number of cache misses");

        EmailSentTotal = _meter.CreateCounter<long>(
            "workhub.email.sent",
            unit: "{emails}",
            description: "Emails delivered successfully");

        EmailFailedTotal = _meter.CreateCounter<long>(
            "workhub.email.failed",
            unit: "{emails}",
            description: "Emails that failed to send");

        BackgroundJobDurationMs = _meter.CreateHistogram<double>(
            "workhub.backgroundjob.duration",
            unit: "ms",
            description: "Background job execution duration");

        OutboxUnprocessedGauge = _meter.CreateObservableGauge(
            "workhub_outbox_unprocessed_messages",
            ObserveOutboxUnprocessed,
            unit: "{messages}",
            description: "Current number of unprocessed outbox messages");

        OutboxDeadLetterGauge = _meter.CreateObservableGauge(
            "workhub_outbox_dead_letter_total",
            ObserveOutboxDeadLetters,
            unit: "{messages}",
            description: "Current number of dead-letter outbox messages");
    }

    private static IEnumerable<Measurement<long>> ObserveOutboxUnprocessed()
    {
        yield return new Measurement<long>(OutboxTelemetryState.UnprocessedCount);
    }

    private static IEnumerable<Measurement<long>> ObserveOutboxDeadLetters()
    {
        yield return new Measurement<long>(OutboxTelemetryState.DeadLetterCount);
    }

    public void Dispose() => _meter.Dispose();
}
