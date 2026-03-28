using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Chat.Application.Commands.SendMessage;

public sealed record SendMessageCommand(
    Guid RoomId,
    string Content,
    List<string>? AttachmentUrls) : ICommand<Result<Guid>>;
