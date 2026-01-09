using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Teams.Application.Commands.AddTeamMember;

public sealed record AddTeamMemberCommand(
    Guid TeamId,
    Guid UserId) : ICommand<Result>;
