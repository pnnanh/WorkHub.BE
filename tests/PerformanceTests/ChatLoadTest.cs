using System.Diagnostics;

namespace PerformanceTests;

public static class ChatLoadTest
{
    public static async Task<LoadTestResult> RunAsync(HttpClient client, string roomId, int messageCount = 200, CancellationToken cancellationToken = default)
    {
        var endpoint = $"/api/v1/chat/rooms/{roomId}/messages?pageSize={messageCount}";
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

public sealed record LoadTestResult(
    string Endpoint,
    int StatusCode,
    long DurationMs,
    int ResponseSizeBytes);
