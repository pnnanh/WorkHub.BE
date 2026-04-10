using Organization.Application.Services;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;

namespace Organization.Infrastructure.Services;

public sealed class OrganizationUserLookupService : IOrganizationUserLookupService
{
    private readonly IUserIdentityIntegrationService _userIdentityIntegrationService;

    public OrganizationUserLookupService(IUserIdentityIntegrationService userIdentityIntegrationService)
    {
        _userIdentityIntegrationService = userIdentityIntegrationService;
    }

    public async Task<bool> ExistsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _userIdentityIntegrationService.ExistsAsync(userId, cancellationToken);
    }

    public async Task<bool> IsActiveAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _userIdentityIntegrationService.GetByIdAsync(userId, cancellationToken);
        return user is not null && user.Status == UserStatus.Active;
    }
}
