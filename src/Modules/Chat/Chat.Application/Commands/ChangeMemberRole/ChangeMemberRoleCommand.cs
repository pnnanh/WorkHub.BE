using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;

namespace Chat.Application.Commands.ChangeMemberRole;

public sealed record ChangeMemberRoleCommand(
    Guid RoomId,
    Guid UserId,
    RoomMemberRole NewRole
) : ICommand<Result>;
