namespace Infrastructure.Observability;

public static class OutboxTelemetryState
{
    private static long _unprocessedCount;
    private static long _deadLetterCount;

    public static long UnprocessedCount => Interlocked.Read(ref _unprocessedCount);

    public static long DeadLetterCount => Interlocked.Read(ref _deadLetterCount);

    public static void SetCounts(long unprocessedCount, long deadLetterCount)
    {
        Interlocked.Exchange(ref _unprocessedCount, unprocessedCount);
        Interlocked.Exchange(ref _deadLetterCount, deadLetterCount);
    }
}
