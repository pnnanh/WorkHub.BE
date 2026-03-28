using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;

namespace Organization.Application.Commands.UpdateMemberRole;

public sealed record UpdateMemberRoleCommand(
    Guid OrganizationId,
    Guid UserId,
    OrganizationMemberRole NewRole) : ICommand<Result>;
