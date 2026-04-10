using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Organization.Application.Commands.DeclineInvitation;

public sealed record DeclineInvitationCommand(
    Guid OrganizationId,
    Guid InvitationId) : ICommand<Result>;
