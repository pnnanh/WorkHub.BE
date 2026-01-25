using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Organization.Application.Commands.ResendInvitation;

public sealed record ResendInvitationCommand(
    Guid OrganizationId,
    Guid InvitationId) : ICommand<Result>;
