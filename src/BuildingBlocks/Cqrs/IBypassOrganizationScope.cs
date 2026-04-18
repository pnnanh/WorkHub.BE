namespace BuildingBlocks.Cqrs;

/// <summary>
/// Marker interface for commands/queries that need to bypass organization scoping.
/// Used with SystemGuardBehavior to restrict access to admin-only operations.
/// Example: Dead letter queue retrieval, system cleanup operations.
/// </summary>
public interface IBypassOrganizationScope { }
