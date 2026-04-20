using BuildingBlocks.Domain;
using BuildingBlocks.IntegrationEvents;
using BuildingBlocks.Results;
using Chat.Domain.Entities;
using Chat.Domain.Events;
using Chat.Domain.ValueObjects;
using SharedKernel.Domain.Enums;

namespace Chat.Domain.Aggregates;

public sealed class Message : AggregateRoot<MessageId>
{
    private readonly List<MessageReaction> _reactions = new();

    public Guid ChatRoomId { get; private set; }
    public Guid SenderId { get; private set; }
    public MessageContent Content { get; private set; } = null!;
    public List<string> AttachmentUrls { get; private set; } = new();
    public DateTime SentAt { get; private set; }
    public DateTime? EditedAt { get; private set; }
    public new bool IsDeleted { get; private set; }
    public Guid? ParentMessageId { get; private set; }
    public int ReplyCount { get; private set; }
    public bool IsPinned { get; private set; }
    public Guid? PinnedById { get; private set; }
    public DateTime? PinnedAt { get; private set; }
    /// <summary>
    /// Monotonically increasing per-room sequence number for reliable ordering
    /// across multiple nodes. Assigned by <c>IChatSequenceService</c> (Redis INCR).
    /// </summary>
    public long SequenceNumber { get; private set; }
    /// <summary>
    /// Client-provided idempotency key. Allows clients to safely retry sends on network
    /// timeout without creating duplicate messages.
    /// </summary>
    public Guid? ClientMessageId { get; private set; }
    public IReadOnlyCollection<MessageReaction> Reactions => _reactions.AsReadOnly();

    private Message() { } // EF Core

    private Message(
        MessageId id,
        Guid chatRoomId,
        Guid senderId,
        MessageContent content,
        List<string>? attachmentUrls,
        DateTime utcNow,
        long sequenceNumber,
        Guid? clientMessageId = null,
        Guid? parentMessageId = null) : base(id)
    {
        ChatRoomId = chatRoomId;
        SenderId = senderId;
        Content = content;
        AttachmentUrls = attachmentUrls ?? new List<string>();
        SentAt = utcNow;
        SequenceNumber = sequenceNumber;
        ClientMessageId = clientMessageId;
        ParentMessageId = parentMessageId;
    }

    public static Result<Message> Create(
        Guid chatRoomId,
        Guid senderId,
        string content,
        DateTime utcNow,
        long sequenceNumber,
        Guid? clientMessageId = null,
        List<string>? attachmentUrls = null,
        Guid? parentMessageId = null)
    {
        var contentResult = MessageContent.Create(content);
        if (contentResult.IsFailure)
            return Result<Message>.Failure(contentResult.Error);

        if (attachmentUrls != null && attachmentUrls.Count > 10)
            return Result<Message>.Failure(
                Error.Validation(ErrorCodes.MessageTooManyAttachments, "Cannot attach more than 10 files"));

        var id = MessageId.New();
        var message = new Message(
            id,
            chatRoomId,
            senderId,
            contentResult.Value,
            attachmentUrls,
            utcNow,
            sequenceNumber,
            clientMessageId,
            parentMessageId);

        message.RaiseDomainEvent(new MessageSentDomainEvent(
            id.Value,
            chatRoomId,
            senderId,
            content));

        message.RaiseDomainEvent(new MessageSentIntegrationEvent(
            id.Value,
            chatRoomId,
            senderId,
            content));

        return Result<Message>.Success(message);
    }

    public void RaiseMentionEvents(List<Guid> mentionedUserIds)
    {
        if (mentionedUserIds.Count > 0)
        {
            RaiseDomainEvent(new UsersMentionedDomainEvent(
                Id.Value,
                ChatRoomId,
                SenderId,
                mentionedUserIds));
        }
    }

    public Result Edit(string newContent, DateTime utcNow)
    {
        if (IsDeleted)
            return Result.Failure(
                Error.Validation(ErrorCodes.MessageCannotEditDeleted, "Cannot edit deleted message"));

        if ((utcNow - SentAt).TotalHours > 1)
            return Result.Failure(
                Error.Validation(ErrorCodes.MessageEditTimeExpired, "Cannot edit message after 1 hour"));

        var contentResult = MessageContent.Create(newContent);
        if (contentResult.IsFailure)
            return Result.Failure(contentResult.Error);

        Content = contentResult.Value;
        EditedAt = utcNow;

        RaiseDomainEvent(new MessageEditedDomainEvent(Id.Value, ChatRoomId, newContent));

        return Result.Success();
    }

    public Result DeleteMessage(DateTime utcNow)
    {
        if (IsDeleted)
            return Result.Failure(
                Error.Validation(ErrorCodes.MessageAlreadyDeleted, "Message is already deleted"));

        if ((utcNow - SentAt).TotalHours > 24)
            return Result.Failure(
                Error.Validation(ErrorCodes.MessageDeleteTimeExpired, "Cannot delete message after 24 hours"));

        IsDeleted = true;

        RaiseDomainEvent(new MessageDeletedDomainEvent(Id.Value, ChatRoomId));

        return Result.Success();
    }

    public Result AddReaction(Guid userId, Reaction reaction, DateTime utcNow)
    {
        if (IsDeleted)
            return Result.Failure(
                Error.Validation(ErrorCodes.MessageCannotReactToDeleted, "Cannot react to deleted message"));

        // Remove existing reaction from this user
        var existingReaction = _reactions.FirstOrDefault(r => r.UserId == userId);
        if (existingReaction != null)
        {
            _reactions.Remove(existingReaction);
        }

        // Add new reaction
        _reactions.Add(new MessageReaction(
            Guid.NewGuid(),
            Id.Value,
            userId,
            reaction,
            utcNow));

        RaiseDomainEvent(new MessageReactedDomainEvent(Id.Value, userId, reaction));

        return Result.Success();
    }

    public Result RemoveReaction(Guid userId)
    {
        var reaction = _reactions.FirstOrDefault(r => r.UserId == userId);
        if (reaction is null)
            return Result.Failure(
                Error.NotFound(ErrorCodes.MessageReactionNotFound, "Reaction not found"));

        _reactions.Remove(reaction);

        return Result.Success();
    }

    public void IncrementReplyCount()
    {
        ReplyCount++;
    }

    public Result Pin(Guid userId, DateTime utcNow)
    {
        if (IsDeleted)
            return Result.Failure(
                Error.Validation(ErrorCodes.MessageAlreadyDeleted, "Cannot pin deleted message"));

        if (IsPinned)
            return Result.Failure(
                Error.Validation(ErrorCodes.MessageAlreadyPinned, "Message is already pinned"));

        IsPinned = true;
        PinnedById = userId;
        PinnedAt = utcNow;

        RaiseDomainEvent(new MessagePinnedDomainEvent(Id.Value, ChatRoomId, userId));

        return Result.Success();
    }

    public Result Unpin()
    {
        if (!IsPinned)
            return Result.Failure(
                Error.Validation(ErrorCodes.MessageNotPinned, "Message is not pinned"));

        IsPinned = false;
        PinnedById = null;
        PinnedAt = null;

        RaiseDomainEvent(new MessageUnpinnedDomainEvent(Id.Value, ChatRoomId));

        return Result.Success();
    }
}
