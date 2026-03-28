using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Teams.Application.Commands.UnarchiveTeam;

public sealed record UnarchiveTeamCommand(Guid TeamId) : ICommand<Result>;
