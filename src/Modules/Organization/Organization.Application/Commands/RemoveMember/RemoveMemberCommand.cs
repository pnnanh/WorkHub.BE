using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Organization.Application.Commands.RemoveMember;

public sealed record RemoveMemberCommand(
    Guid OrganizationId,
    Guid UserId) : ICommand<Result>;
