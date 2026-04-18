using SharedKernel.Interfaces;

namespace Infrastructure.Services;

public sealed class OrganizationContext : IOrganizationContext
{
    private bool _isSet;

    public Guid? OrganizationId { get; private set; }

    public bool HasOrganizationContext => _isSet;

    public void SetOrganizationId(Guid organizationId)
    {
        if (_isSet)
        {
            throw new InvalidOperationException("Organization context is already set for the current request.");
        }

        OrganizationId = organizationId;
        _isSet = true;
    }
}
