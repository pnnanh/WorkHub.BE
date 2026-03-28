using Organization.Application.Services;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;

namespace Organization.Infrastructure.Services;

public sealed class OrganizationUserLookupService : IOrganizationUserLookupService
{
    private readonly IUserRepository _userRepository;

    public OrganizationUserLookupService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<bool> ExistsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(new UserId(userId), cancellationToken);
        return user is not null;
    }
}
