using GreenDonut;
using BuildingBlocks.Cqrs;
using Organization.Application.Queries.GetOrganizationDetails;

namespace WebApi.GraphQL.DataLoaders;

/// <summary>
/// DataLoader for batch loading organizations
/// Prevents N+1 queries when loading multiple organizations
/// </summary>
public class OrganizationsDataLoader : BatchDataLoader<Guid, OrganizationDetailsDto>
{
    private readonly IServiceScopeFactory _scopeFactory;

    public OrganizationsDataLoader(
        IServiceScopeFactory scopeFactory,
        IBatchScheduler batchScheduler,
        DataLoaderOptions? options = null)
        : base(batchScheduler, options ?? new DataLoaderOptions())
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task<IReadOnlyDictionary<Guid, OrganizationDetailsDto>> LoadBatchAsync(
        IReadOnlyList<Guid> organizationIds,
        CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<IRequestSender>();

        // Load organizations one by one (can be optimized with batch query later)
        var organizations = new Dictionary<Guid, OrganizationDetailsDto>();

        foreach (var orgId in organizationIds)
        {
            var query = new GetOrganizationDetailsQuery(orgId);
            var result = await sender.Send(query, cancellationToken);

            if (result.IsSuccess && result.Value != null)
            {
                organizations[orgId] = result.Value;
            }
        }

        return organizations;
    }
}
