using System.Collections.Concurrent;
using System.Diagnostics;

namespace Infrastructure.Observability;

/// <summary>
/// Service for collecting application metrics
/// </summary>
public interface IMetricsService
{
    void RecordRequest(string endpoint, int statusCode, long durationMs);
    void RecordCacheHit(string key);
    void RecordCacheMiss(string key);
    void RecordBackgroundJobDuration(string jobName, long durationMs);
    void RecordEmailSent(bool success);
    MetricsSummary GetSummary();
}

public sealed class MetricsService : IMetricsService
{
    private readonly WorkHubInstrumentation _instrumentation;
    private readonly ConcurrentDictionary<string, EndpointMetrics> _endpointMetrics = new();
    private long _cacheHits;
    private long _cacheMisses;
    private readonly ConcurrentDictionary<string, JobMetrics> _jobMetrics = new();
    private long _emailsSent;
    private long _emailsFailed;
    private readonly Stopwatch _uptime = Stopwatch.StartNew();

    public MetricsService(WorkHubInstrumentation instrumentation)
    {
        _instrumentation = instrumentation;
    }

    public void RecordRequest(string endpoint, int statusCode, long durationMs)
    {
        var metrics = _endpointMetrics.GetOrAdd(endpoint, _ => new EndpointMetrics());
        
        Interlocked.Increment(ref metrics.RequestCount);
        
        if (statusCode >= 200 && statusCode < 300)
            Interlocked.Increment(ref metrics.SuccessCount);
        else if (statusCode >= 400 && statusCode < 500)
            Interlocked.Increment(ref metrics.ClientErrorCount);
        else if (statusCode >= 500)
            Interlocked.Increment(ref metrics.ServerErrorCount);

        // Accumulate total duration atomically; average is computed at read time in GetSummary()
        Interlocked.Add(ref metrics.TotalDurationMs, durationMs);

        // Track min/max
        UpdateMin(ref metrics.MinDurationMs, durationMs);
        UpdateMax(ref metrics.MaxDurationMs, durationMs);

        // OTel instruments
        _instrumentation.HttpRequestTotal.Add(1,
            new KeyValuePair<string, object?>("endpoint", endpoint),
            new KeyValuePair<string, object?>("http.response.status_code", statusCode));
        _instrumentation.HttpRequestDurationMs.Record(durationMs,
            new KeyValuePair<string, object?>("endpoint", endpoint),
            new KeyValuePair<string, object?>("http.response.status_code", statusCode));
    }

    public void RecordCacheHit(string key)
    {
        Interlocked.Increment(ref _cacheHits);
        _instrumentation.CacheHitTotal.Add(1);
    }

    public void RecordCacheMiss(string key)
    {
        Interlocked.Increment(ref _cacheMisses);
        _instrumentation.CacheMissTotal.Add(1);
    }

    public void RecordBackgroundJobDuration(string jobName, long durationMs)
    {
        var metrics = _jobMetrics.GetOrAdd(jobName, _ => new JobMetrics());
        
        Interlocked.Increment(ref metrics.ExecutionCount);
        
        // Accumulate total duration atomically; average is computed at read time
        Interlocked.Add(ref metrics.TotalDurationMs, durationMs);

        metrics.LastExecutedAt = DateTime.UtcNow;
        _instrumentation.BackgroundJobDurationMs.Record(durationMs,
            new KeyValuePair<string, object?>("job.name", jobName));
    }

    public void RecordEmailSent(bool success)
    {
        if (success)
        {
            Interlocked.Increment(ref _emailsSent);
            _instrumentation.EmailSentTotal.Add(1);
        }
        else
        {
            Interlocked.Increment(ref _emailsFailed);
            _instrumentation.EmailFailedTotal.Add(1);
        }
    }

    public MetricsSummary GetSummary()
    {
        var totalRequests = _endpointMetrics.Values.Sum(m => m.RequestCount);
        var cacheTotal = Interlocked.Read(ref _cacheHits) + Interlocked.Read(ref _cacheMisses);
        var cacheHitRate = cacheTotal > 0 
            ? (double)Interlocked.Read(ref _cacheHits) / cacheTotal * 100 
            : 0;

        return new MetricsSummary
        {
            UptimeSeconds = (long)_uptime.Elapsed.TotalSeconds,
            TotalRequests = totalRequests,
            CacheHitRate = cacheHitRate,
            CacheHits = Interlocked.Read(ref _cacheHits),
            CacheMisses = Interlocked.Read(ref _cacheMisses),
            EmailsSent = Interlocked.Read(ref _emailsSent),
            EmailsFailed = Interlocked.Read(ref _emailsFailed),
            EndpointMetrics = _endpointMetrics.ToDictionary(
                kvp => kvp.Key,
                kvp => new EndpointMetricsDto
                {
                    RequestCount = kvp.Value.RequestCount,
                    SuccessCount = kvp.Value.SuccessCount,
                    ClientErrorCount = kvp.Value.ClientErrorCount,
                    ServerErrorCount = kvp.Value.ServerErrorCount,
                    AverageDurationMs = kvp.Value.RequestCount > 0
                        ? kvp.Value.TotalDurationMs / kvp.Value.RequestCount
                        : 0,
                    MinDurationMs = kvp.Value.MinDurationMs,
                    MaxDurationMs = kvp.Value.MaxDurationMs
                }),
            BackgroundJobs = _jobMetrics.ToDictionary(
                kvp => kvp.Key,
                kvp => new JobMetricsDto
                {
                    ExecutionCount = kvp.Value.ExecutionCount,
                    AverageDurationMs = kvp.Value.ExecutionCount > 0
                        ? kvp.Value.TotalDurationMs / kvp.Value.ExecutionCount
                        : 0,
                    LastExecutedAt = kvp.Value.LastExecutedAt
                })
        };
    }

    private static void UpdateMin(ref long currentMin, long value)
    {
        long initialValue;
        do
        {
            initialValue = Interlocked.Read(ref currentMin);
            if (initialValue == 0 || value < initialValue)
            {
                if (Interlocked.CompareExchange(ref currentMin, value, initialValue) == initialValue)
                    break;
            }
            else
            {
                break;
            }
        } while (true);
    }

    private static void UpdateMax(ref long currentMax, long value)
    {
        long initialValue;
        do
        {
            initialValue = Interlocked.Read(ref currentMax);
            if (value > initialValue)
            {
                if (Interlocked.CompareExchange(ref currentMax, value, initialValue) == initialValue)
                    break;
            }
            else
            {
                break;
            }
        } while (true);
    }
}

public sealed class EndpointMetrics
{
    public long RequestCount;
    public long SuccessCount;
    public long ClientErrorCount;
    public long ServerErrorCount;
    public long TotalDurationMs;   // Replaces AverageDurationMs — average computed at read time
    public long MinDurationMs;
    public long MaxDurationMs;
}

public sealed class JobMetrics
{
    public long ExecutionCount;
    public long TotalDurationMs;   // Replaces AverageDurationMs — average computed at read time
    public DateTime? LastExecutedAt;
}

public sealed class MetricsSummary
{
    public long UptimeSeconds { get; init; }
    public long TotalRequests { get; init; }
    public double CacheHitRate { get; init; }
    public long CacheHits { get; init; }
    public long CacheMisses { get; init; }
    public long EmailsSent { get; init; }
    public long EmailsFailed { get; init; }
    public Dictionary<string, EndpointMetricsDto> EndpointMetrics { get; init; } = new();
    public Dictionary<string, JobMetricsDto> BackgroundJobs { get; init; } = new();
}

public sealed class EndpointMetricsDto
{
    public long RequestCount { get; init; }
    public long SuccessCount { get; init; }
    public long ClientErrorCount { get; init; }
    public long ServerErrorCount { get; init; }
    public long AverageDurationMs { get; init; }
    public long MinDurationMs { get; init; }
    public long MaxDurationMs { get; init; }
}

public sealed class JobMetricsDto
{
    public long ExecutionCount { get; init; }
    public long AverageDurationMs { get; init; }
    public DateTime? LastExecutedAt { get; init; }
}
