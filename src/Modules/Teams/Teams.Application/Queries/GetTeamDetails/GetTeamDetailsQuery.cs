using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Teams.Application.Queries.GetTeamDetails;

public sealed record GetTeamDetailsQuery(Guid TeamId) : IQuery<Result<TeamDetailsDto>>;
