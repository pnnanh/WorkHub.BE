using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Chat.Application.Commands.MuteRoom;

public sealed record MuteRoomCommand(Guid RoomId, DateTime? MutedUntil) : ICommand<Result>;
