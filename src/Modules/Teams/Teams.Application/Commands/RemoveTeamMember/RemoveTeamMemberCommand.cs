using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Teams.Application.Commands.RemoveTeamMember;

public sealed record RemoveTeamMemberCommand(
    Guid TeamId,
    Guid UserId) : ICommand<Result>;
