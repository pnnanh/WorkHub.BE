namespace BuildingBlocks.Persistence;

public interface IOrganizationScoped
{
    Guid OrganizationId { get; }
}
