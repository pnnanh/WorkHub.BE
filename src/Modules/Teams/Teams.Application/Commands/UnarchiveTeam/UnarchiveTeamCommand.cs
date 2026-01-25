using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Teams.Application.Commands.UnarchiveTeam;

public sealed record UnarchiveTeamCommand(Guid TeamId) : ICommand<Result>;
