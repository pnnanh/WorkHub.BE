using GreenDonut;
using BuildingBlocks.Cqrs;
using Teams.Application.Queries.GetTeamDetails;
using Teams.Application.Queries.GetTeamsByIds;

namespace WebApi.GraphQL.DataLoaders;

/// <summary>
/// DataLoader for batch loading teams
/// Prevents N+1 queries when loading multiple teams
/// </summary>
public class TeamsDataLoader : BatchDataLoader<Guid, TeamDetailsDto>
{
    private readonly IRequestSender _sender;

    public TeamsDataLoader(
        IRequestSender sender,
        IBatchScheduler batchScheduler,
        DataLoaderOptions? options = null)
        : base(batchScheduler, options ?? new DataLoaderOptions())
    {
        _sender = sender;
    }

    protected override async Task<IReadOnlyDictionary<Guid, TeamDetailsDto>> LoadBatchAsync(
        IReadOnlyList<Guid> teamIds,
        CancellationToken cancellationToken)
    {
        var query = new GetTeamsByIdsQuery(teamIds);
        var result = await _sender.Send(query, cancellationToken);

        if (!result.IsSuccess || result.Value is null)
            return new Dictionary<Guid, TeamDetailsDto>();

        return result.Value.ToDictionary(t => t.Id);
    }
}
