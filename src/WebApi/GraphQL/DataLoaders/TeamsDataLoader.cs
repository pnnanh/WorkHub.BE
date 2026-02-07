using GreenDonut;
using MediatR;
using Teams.Application.Queries.GetTeamDetails;

namespace WebApi.GraphQL.DataLoaders;

/// <summary>
/// DataLoader for batch loading teams
/// Prevents N+1 queries when loading multiple teams
/// </summary>
public class TeamsDataLoader : BatchDataLoader<Guid, TeamDetailsDto>
{
    private readonly IMediator _mediator;

    public TeamsDataLoader(
        IMediator mediator,
        IBatchScheduler batchScheduler,
        DataLoaderOptions? options = null)
        : base(batchScheduler, options ?? new DataLoaderOptions())
    {
        _mediator = mediator;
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
            var result = await _mediator.Send(query, cancellationToken);

            if (result.IsSuccess && result.Value != null)
            {
                teams[teamId] = result.Value;
            }
        }

        return teams;
    }
}
