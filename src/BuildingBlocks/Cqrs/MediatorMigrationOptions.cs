namespace BuildingBlocks.Cqrs;

/// <summary>
/// Controls runtime mode for mediator migration.
/// </summary>
public sealed class MediatorMigrationOptions
{
    public const string SectionName = "MediatorMigration";

    // Supported values: Adapter, DualRun, Custom
    public string Mode { get; set; } = "Adapter";

    public bool EnableResultComparison { get; set; } = true;

    // Commands are excluded by default to avoid duplicate side effects during shadow execution.
    public bool DualRunCommands { get; set; } = false;
}
