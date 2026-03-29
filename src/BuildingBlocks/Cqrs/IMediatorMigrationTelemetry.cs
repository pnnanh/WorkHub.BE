namespace BuildingBlocks.Cqrs;

/// <summary>
/// Tracks dual-run parity outcomes during mediator migration.
/// </summary>
public interface IMediatorMigrationTelemetry
{
    void RecordParityMatch(Type requestType);

    void RecordParityMismatch(Type requestType);

    void RecordShadowExecutionError(Type requestType, Exception exception);
}
