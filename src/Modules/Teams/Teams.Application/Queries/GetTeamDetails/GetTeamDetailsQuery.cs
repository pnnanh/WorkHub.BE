using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Teams.Application.Queries.GetTeamDetails;

public sealed record GetTeamDetailsQuery(Guid TeamId) : IQuery<Result<TeamDetailsDto>>;
