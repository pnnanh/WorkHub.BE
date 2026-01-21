using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

public sealed record TaskCommentDeletedDomainEvent(
    Guid TaskId,
    Guid CommentId,
    Guid UserId) : DomainEvent;
