using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Teams.Application.Commands.ArchiveTeam;

public sealed record ArchiveTeamCommand(Guid TeamId) : ICommand<Result>;
