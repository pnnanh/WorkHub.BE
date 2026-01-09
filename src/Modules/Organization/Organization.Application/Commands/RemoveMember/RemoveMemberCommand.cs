using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Organization.Application.Commands.RemoveMember;

public sealed record RemoveMemberCommand(
    Guid OrganizationId,
    Guid UserId) : ICommand<Result>;
