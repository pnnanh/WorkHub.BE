using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

public sealed record TaskCommentUpdatedDomainEvent(
    Guid TaskId,
    Guid CommentId,
    Guid UserId,
    string NewContent) : DomainEvent;
