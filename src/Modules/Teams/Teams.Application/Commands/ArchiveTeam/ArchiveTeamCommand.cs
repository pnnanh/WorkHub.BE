using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Teams.Application.Commands.ArchiveTeam;

public sealed record ArchiveTeamCommand(Guid TeamId) : ICommand<Result>;
