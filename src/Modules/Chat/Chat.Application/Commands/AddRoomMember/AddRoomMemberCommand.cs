using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Chat.Application.Commands.AddRoomMember;

public sealed record AddRoomMemberCommand(
    Guid RoomId,
    Guid UserId) : ICommand<Result>;
