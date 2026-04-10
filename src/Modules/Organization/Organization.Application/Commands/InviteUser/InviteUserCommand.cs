using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;

namespace Organization.Application.Commands.InviteUser;

public sealed record InviteUserCommand(
    Guid OrganizationId,
    string Email,
    OrganizationMemberRole Role) : ICommand<Result<Guid>>;
