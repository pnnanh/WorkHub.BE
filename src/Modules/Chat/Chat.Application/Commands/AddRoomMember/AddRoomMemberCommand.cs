using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Chat.Application.Commands.AddRoomMember;

public sealed record AddRoomMemberCommand(
    Guid RoomId,
    Guid UserId) : ICommand<Result>;
