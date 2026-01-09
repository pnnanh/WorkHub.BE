using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Chat.Application.Commands.SendMessage;

public sealed record SendMessageCommand(
    Guid RoomId,
    string Content,
    List<string>? AttachmentUrls) : ICommand<Result<Guid>>;
