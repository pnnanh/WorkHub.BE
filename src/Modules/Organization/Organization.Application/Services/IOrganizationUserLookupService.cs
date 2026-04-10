namespace Organization.Application.Services;

public interface IOrganizationUserLookupService
{
    Task<bool> ExistsAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<bool> IsActiveAsync(Guid userId, CancellationToken cancellationToken = default);
}
