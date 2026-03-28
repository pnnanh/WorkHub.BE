namespace Organization.Application.Services;

public interface IOrganizationUserLookupService
{
    Task<bool> ExistsAsync(Guid userId, CancellationToken cancellationToken = default);
}
