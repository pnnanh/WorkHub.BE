namespace SharedKernel.Interfaces;

public interface IOrganizationContext
{
    Guid? OrganizationId { get; }
    bool HasOrganizationContext { get; }
    void SetOrganizationId(Guid organizationId);
}
