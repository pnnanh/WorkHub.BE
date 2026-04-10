using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Teams.Application.Queries.GetTeamDetails;

namespace Teams.Application.Queries.GetTeamsByIds;

public sealed record GetTeamsByIdsQuery(IReadOnlyList<Guid> TeamIds)
    : IQuery<Result<List<TeamDetailsDto>>>;
