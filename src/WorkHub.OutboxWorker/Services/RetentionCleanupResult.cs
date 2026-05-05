namespace WorkHub.OutboxWorker.Services;

/// <summary>
/// Summary of a single retention cleanup run.
/// </summary>
public sealed class RetentionCleanupResult
{
    public DateTimeOffset StartedAt { get; init; }
    public DateTimeOffset CompletedAt { get; init; }
    public TimeSpan Duration => CompletedAt - StartedAt;
    public IReadOnlyList<RetentionCleanupStepResult> Steps { get; init; } = [];
    public bool HasErrors => Steps.Any(s => !s.Succeeded);
}

/// <summary>
/// Result of an individual cleanup step.
/// </summary>
public sealed class RetentionCleanupStepResult
{
    public string StepName { get; init; } = string.Empty;
    public bool Succeeded { get; init; }
    public string? ErrorMessage { get; init; }
    public TimeSpan Duration { get; init; }
}
