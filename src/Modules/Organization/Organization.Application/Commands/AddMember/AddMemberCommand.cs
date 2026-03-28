using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;

namespace Organization.Application.Commands.AddMember;

public sealed record AddMemberCommand(
    Guid OrganizationId,
    Guid UserId,
    OrganizationMemberRole Role) : ICommand<Result>;
