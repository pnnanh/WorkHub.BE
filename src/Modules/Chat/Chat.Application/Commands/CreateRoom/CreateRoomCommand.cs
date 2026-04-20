using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;

namespace Chat.Application.Commands.CreateRoom;

public sealed record CreateRoomCommand(
    string? Name,
    ChatRoomType Type,
    List<Guid> MemberIds) : ICommand<Result<Guid>>, IRequiresOrganizationContext;
