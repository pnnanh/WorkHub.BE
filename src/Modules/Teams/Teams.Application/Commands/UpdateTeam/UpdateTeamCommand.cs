using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Teams.Application.Commands.UpdateTeam;

public sealed record UpdateTeamCommand(
    Guid TeamId,
    string Name,
    string? Description) : ICommand<Result>;
