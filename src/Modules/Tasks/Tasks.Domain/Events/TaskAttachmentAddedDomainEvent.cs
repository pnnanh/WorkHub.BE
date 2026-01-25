using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

public sealed record TaskAttachmentAddedDomainEvent(
    Guid TaskId,
    Guid FileId) : DomainEvent;
