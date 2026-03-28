using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Teams.Application.Commands.AddTeamMember;

public sealed record AddTeamMemberCommand(
    Guid TeamId,
    Guid UserId) : ICommand<Result>;
