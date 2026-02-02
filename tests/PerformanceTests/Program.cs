using System.Collections.Concurrent;
using System.Diagnostics;

var options = LoadTestOptions.Parse(args);

using var handler = new SocketsHttpHandler
{
    MaxConnectionsPerServer = options.Concurrency
};

using var httpClient = new HttpClient(handler)
{
    BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute)
};

var stats = new LoadTestStats();
using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(options.DurationSeconds));

var workers = Enumerable.Range(0, options.Concurrency)
    .Select(_ => Task.Run(() => RunWorkerAsync(httpClient, options.Endpoints, stats, cts.Token)));

await Task.WhenAll(workers);

stats.Print(options.DurationSeconds);

static async Task RunWorkerAsync(
    HttpClient httpClient,
    string[] endpoints,
    LoadTestStats stats,
    CancellationToken cancellationToken)
{
    while (!cancellationToken.IsCancellationRequested)
    {
        var endpoint = endpoints[stats.NextEndpointIndex(endpoints.Length)];
        var start = Stopwatch.GetTimestamp();

        try
        {
            using var response = await httpClient.GetAsync(endpoint, cancellationToken);
            var elapsedMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            stats.Record(response.IsSuccessStatusCode, elapsedMs);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            break;
        }
        catch (Exception)
        {
            var elapsedMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            stats.Record(false, elapsedMs);
        }
    }
}

sealed class LoadTestOptions
{
    public string BaseUrl { get; init; } = "http://localhost:5000";
    public int DurationSeconds { get; init; } = 30;
    public int Concurrency { get; init; } = 10;
    public string[] Endpoints { get; init; } = ["/health"];

    public static LoadTestOptions Parse(string[] args)
    {
        var baseUrl = "http://localhost:5000";
        var durationSeconds = 30;
        var concurrency = 10;
        var endpoints = new[] { "/health" };

        for (var index = 0; index < args.Length; index++)
        {
            var arg = args[index];
            if (arg.Equals("--base-url", StringComparison.OrdinalIgnoreCase) && index + 1 < args.Length)
            {
                baseUrl = args[++index];
                continue;
            }

            if (arg.Equals("--duration-seconds", StringComparison.OrdinalIgnoreCase) && index + 1 < args.Length)
            {
                if (int.TryParse(args[++index], out var parsed))
                {
                    durationSeconds = Math.Max(parsed, 1);
                }

                continue;
            }

            if (arg.Equals("--concurrency", StringComparison.OrdinalIgnoreCase) && index + 1 < args.Length)
            {
                if (int.TryParse(args[++index], out var parsed))
                {
                    concurrency = Math.Max(parsed, 1);
                }

                continue;
            }

            if (arg.Equals("--endpoints", StringComparison.OrdinalIgnoreCase) && index + 1 < args.Length)
            {
                var value = args[++index];
                endpoints = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            }
        }

        return new LoadTestOptions
        {
            BaseUrl = baseUrl,
            DurationSeconds = durationSeconds,
            Concurrency = concurrency,
            Endpoints = endpoints.Length == 0 ? ["/health"] : endpoints
        };
    }
}

sealed class LoadTestStats
{
    private readonly ConcurrentBag<double> _latencies = [];
    private long _total;
    private long _success;
    private long _failure;
    private long _endpointIndex;

    public int NextEndpointIndex(int endpointCount)
        => (int)(Interlocked.Increment(ref _endpointIndex) % endpointCount);

    public void Record(bool success, double latencyMs)
    {
        Interlocked.Increment(ref _total);

        if (success)
        {
            Interlocked.Increment(ref _success);
        }
        else
        {
            Interlocked.Increment(ref _failure);
        }

        _latencies.Add(latencyMs);
    }

    public void Print(int durationSeconds)
    {
        var total = Interlocked.Read(ref _total);
        var success = Interlocked.Read(ref _success);
        var failure = Interlocked.Read(ref _failure);
        var throughput = durationSeconds > 0 ? total / (double)durationSeconds : 0;

        var latencies = _latencies.ToArray();
        Array.Sort(latencies);

        var average = latencies.Length == 0 ? 0 : latencies.Average();
        var p50 = Percentile(latencies, 0.50);
        var p95 = Percentile(latencies, 0.95);
        var p99 = Percentile(latencies, 0.99);

        Console.WriteLine("Load test complete");
        Console.WriteLine($"Duration (s): {durationSeconds}");
        Console.WriteLine($"Total requests: {total}");
        Console.WriteLine($"Successes: {success}");
        Console.WriteLine($"Failures: {failure}");
        Console.WriteLine($"Throughput (req/s): {throughput:F2}");
        Console.WriteLine($"Latency avg (ms): {average:F2}");
        Console.WriteLine($"Latency p50 (ms): {p50:F2}");
        Console.WriteLine($"Latency p95 (ms): {p95:F2}");
        Console.WriteLine($"Latency p99 (ms): {p99:F2}");
    }

    private static double Percentile(double[] sortedValues, double percentile)
    {
        if (sortedValues.Length == 0)
        {
            return 0;
        }

        var index = (int)Math.Ceiling(percentile * sortedValues.Length) - 1;
        index = Math.Clamp(index, 0, sortedValues.Length - 1);
        return sortedValues[index];
    }
}
