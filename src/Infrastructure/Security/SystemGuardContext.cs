using BuildingBlocks.Cqrs;
using SharedKernel.Authorization;
using SharedKernel.Interfaces;

namespace Infrastructure.Security;

internal sealed class SystemGuardContext : ISystemGuardContext
{
    private readonly IOrganizationContext _organizationContext;
    private readonly ICurrentUserService _currentUserService;

    public SystemGuardContext(
        IOrganizationContext organizationContext,
        ICurrentUserService currentUserService)
    {
        _organizationContext = organizationContext;
        _currentUserService = currentUserService;
    }

    public bool HasOrganizationContext => _organizationContext.HasOrganizationContext;

    public bool CanBypassOrganizationScope => _currentUserService.IsInRole(Roles.Owner);
}
