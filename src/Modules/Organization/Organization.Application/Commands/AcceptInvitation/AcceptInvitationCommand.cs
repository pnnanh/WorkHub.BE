using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Organization.Application.Commands.AcceptInvitation;

public sealed record AcceptInvitationCommand(
    Guid OrganizationId,
    Guid InvitationId) : ICommand<Result>;
