namespace BuildingBlocks.Cqrs;

/// <summary>
/// Exposes request-level authorization context needed by system guard checks.
/// </summary>
public interface ISystemGuardContext
{
    bool HasOrganizationContext { get; }

    bool CanBypassOrganizationScope { get; }
}
