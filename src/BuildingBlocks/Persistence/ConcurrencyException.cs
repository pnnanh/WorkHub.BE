namespace BuildingBlocks.Persistence;

/// <summary>
/// Thrown when a concurrency conflict is detected during data persistence (e.g., optimistic concurrency via RowVersion).
/// Infrastructure layers should catch EF Core's DbUpdateConcurrencyException and rethrow as this type
/// so Application layers can handle it without depending on EF Core.
/// </summary>
public sealed class ConcurrencyException : Exception
{
    public ConcurrencyException()
        : base("A concurrency conflict occurred. The record was modified by another request.")
    {
    }

    public ConcurrencyException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
