using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Organization.Application.Commands.ResendInvitation;

public sealed record ResendInvitationCommand(
    Guid OrganizationId,
    Guid InvitationId) : ICommand<Result>;
