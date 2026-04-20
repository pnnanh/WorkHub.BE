using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Chat.Application.Commands.SendMessage;

public sealed record SendMessageCommand(
    Guid RoomId,
    string Content,
    List<string>? AttachmentUrls,
    Guid? ParentMessageId = null,
    /// <summary>
    /// Client-provided idempotency key. If provided, the server will return the existing
    /// message ID if a message with this key was already created (safe retry on network timeout).
    /// </summary>
    Guid? ClientMessageId = null) : ICommand<Result<Guid>>;
