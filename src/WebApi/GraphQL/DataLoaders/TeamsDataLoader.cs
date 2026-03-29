using GreenDonut;
using BuildingBlocks.Cqrs;
using Teams.Application.Queries.GetTeamDetails;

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
        // TODO: Create GetTeamsByIdsQuery for batch loading
        // For now, load one by one (will be optimized later)
        var teams = new Dictionary<Guid, TeamDetailsDto>();

        foreach (var teamId in teamIds)
        {
            var query = new GetTeamDetailsQuery(teamId);
            var result = await _sender.Send(query, cancellationToken);

            if (result.IsSuccess && result.Value != null)
            {
                teams[teamId] = result.Value;
            }
        }

        return teams;
    }
}
