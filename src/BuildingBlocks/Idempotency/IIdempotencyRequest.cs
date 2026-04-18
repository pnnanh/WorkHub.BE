namespace BuildingBlocks.Idempotency;

/// <summary>
/// Marker for commands/queries that support deduplication via client-provided idempotency key.
/// </summary>
public interface IIdempotencyRequest
{
    Guid? IdempotencyKey { get; }
}
