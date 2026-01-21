using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Chat.Application.Commands.RemoveRoomMember;

public sealed record RemoveRoomMemberCommand(
    Guid RoomId,
    Guid UserId) : ICommand<Result>;
