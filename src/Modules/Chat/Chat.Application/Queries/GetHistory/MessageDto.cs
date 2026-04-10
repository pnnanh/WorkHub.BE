using SharedKernel.Domain.Enums;

namespace Chat.Application.Queries.GetHistory;

public sealed record MessageReactionDto(
    Guid UserId,
    Reaction Reaction);

public sealed record MessageDto(
    Guid Id,
    Guid SenderId,
    string Content,
    List<string> AttachmentUrls,
    DateTime SentAt,
    DateTime? EditedAt,
    bool IsDeleted,
    List<MessageReactionDto> Reactions,
    Guid? ParentMessageId,
    int ReplyCount);
