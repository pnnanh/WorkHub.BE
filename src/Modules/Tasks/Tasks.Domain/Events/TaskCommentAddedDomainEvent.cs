using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

public sealed record TaskCommentAddedDomainEvent(
    Guid TaskId,
    Guid UserId,
    string Content,
    IReadOnlyList<Guid> MentionedUserIds) : DomainEvent;
