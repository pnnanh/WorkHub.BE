using SharedKernel.Domain.Enums;

namespace Chat.Application.Queries.GetHistory;

public sealed record MessageReactionDto(
    Guid Id,
    Guid MessageId,
    Guid UserId,
    string? UserName,
    Reaction Reaction,
    DateTime CreatedAt);

public sealed record MessageDto(
    Guid Id,
    Guid RoomId,
    Guid SenderId,
    string? SenderName,
    string? SenderAvatar,
    string Content,
    List<string> AttachmentUrls,
    DateTime SentAt,
    DateTime? EditedAt,
    bool IsEdited,
    bool IsDeleted,
    bool IsPinned,
    DateTime? PinnedAt,
    List<MessageReactionDto> Reactions,
    Guid? ParentMessageId,
    int ReplyCount);
