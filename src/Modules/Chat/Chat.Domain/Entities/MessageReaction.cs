using BuildingBlocks.Domain;
using SharedKernel.Domain.Enums;

namespace Chat.Domain.Entities;

public sealed class MessageReaction : Entity<Guid>
{
    public Guid MessageId { get; private set; }
    public Guid UserId { get; private set; }
    public Reaction Reaction { get; private set; }
    public new DateTime CreatedAt { get; private set; }

    private MessageReaction() { } // EF Core

    internal MessageReaction(
        Guid id,
        Guid messageId,
        Guid userId,
        Reaction reaction,
        DateTime utcNow) : base(id)
    {
        MessageId = messageId;
        UserId = userId;
        Reaction = reaction;
        CreatedAt = utcNow;
    }
}
