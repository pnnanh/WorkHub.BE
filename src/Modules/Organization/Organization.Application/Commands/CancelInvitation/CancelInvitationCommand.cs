using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Organization.Application.Commands.CancelInvitation;

public sealed record CancelInvitationCommand(
    Guid OrganizationId,
    Guid InvitationId) : ICommand<Result>;
