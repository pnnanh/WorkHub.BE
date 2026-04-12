using System.Diagnostics;

namespace PerformanceTests;

public static class CalendarLoadTest
{
    public static async Task<LoadTestResult> RunAsync(HttpClient client, DateTime start, DateTime end, CancellationToken cancellationToken = default)
    {
        var endpoint = $"/api/v1/calendar?startDate={start:O}&endDate={end:O}";
        var watch = Stopwatch.StartNew();

        using var response = await client.GetAsync(endpoint, cancellationToken);
        watch.Stop();

        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        return new LoadTestResult(
            Endpoint: endpoint,
            StatusCode: (int)response.StatusCode,
            DurationMs: watch.ElapsedMilliseconds,
            ResponseSizeBytes: body.Length);
    }
}
