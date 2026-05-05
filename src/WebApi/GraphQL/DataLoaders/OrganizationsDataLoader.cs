using GreenDonut;
using BuildingBlocks.Cqrs;
using Organization.Application.Queries.GetOrganizationDetails;
using Organization.Application.Queries.GetOrganizationsByIds;

namespace WebApi.GraphQL.DataLoaders;

/// <summary>
/// DataLoader for batch loading organizations
/// Prevents N+1 queries when loading multiple organizations
/// </summary>
public class OrganizationsDataLoader : BatchDataLoader<Guid, OrganizationDetailsDto>
{
    private readonly IRequestSender _sender;

    public OrganizationsDataLoader(
        IRequestSender sender,
        IBatchScheduler batchScheduler,
        DataLoaderOptions? options = null)
        : base(batchScheduler, options ?? new DataLoaderOptions())
    {
        _sender = sender;
    }

    protected override async Task<IReadOnlyDictionary<Guid, OrganizationDetailsDto>> LoadBatchAsync(
        IReadOnlyList<Guid> organizationIds,
        CancellationToken cancellationToken)
    {
        var query = new GetOrganizationsByIdsQuery(organizationIds);
        var result = await _sender.Send(query, cancellationToken);

        if (!result.IsSuccess || result.Value is null)
            return new Dictionary<Guid, OrganizationDetailsDto>();

        return result.Value.ToDictionary(o => o.Id);
    }
}
