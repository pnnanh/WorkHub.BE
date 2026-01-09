using BuildingBlocks.Domain;
using BuildingBlocks.Result;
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
    public IReadOnlyCollection<MessageReaction> Reactions => _reactions.AsReadOnly();

    private Message() { } // EF Core

    private Message(
        MessageId id,
        Guid chatRoomId,
        Guid senderId,
        MessageContent content,
        List<string>? attachmentUrls) : base(id)
    {
        ChatRoomId = chatRoomId;
        SenderId = senderId;
        Content = content;
        AttachmentUrls = attachmentUrls ?? new List<string>();
        SentAt = DateTime.UtcNow;
    }

    public static Result<Message> Create(
        Guid chatRoomId,
        Guid senderId,
        string content,
        List<string>? attachmentUrls = null)
    {
        var contentResult = MessageContent.Create(content);
        if (contentResult.IsFailure)
            return Result<Message>.Failure(contentResult.Error);

        if (attachmentUrls != null && attachmentUrls.Count > 10)
            return Result<Message>.Failure(
                Error.Validation("Message.TooManyAttachments", "Cannot attach more than 10 files"));

        var id = MessageId.New();
        var message = new Message(
            id,
            chatRoomId,
            senderId,
            contentResult.Value,
            attachmentUrls);

        message.RaiseDomainEvent(new MessageSentDomainEvent(
            id.Value,
            chatRoomId,
            senderId,
            content));

        return Result<Message>.Success(message);
    }

    public Result Edit(string newContent)
    {
        if (IsDeleted)
            return Result.Failure(
                Error.Validation("Message.CannotEditDeleted", "Cannot edit deleted message"));

        if ((DateTime.UtcNow - SentAt).TotalHours > 1)
            return Result.Failure(
                Error.Validation("Message.EditTimeExpired", "Cannot edit message after 1 hour"));

        var contentResult = MessageContent.Create(newContent);
        if (contentResult.IsFailure)
            return Result.Failure(contentResult.Error);

        Content = contentResult.Value;
        EditedAt = DateTime.UtcNow;

        RaiseDomainEvent(new MessageEditedDomainEvent(Id.Value, newContent));

        return Result.Success();
    }

    public Result DeleteMessage()
    {
        if (IsDeleted)
            return Result.Failure(
                Error.Validation("Message.AlreadyDeleted", "Message is already deleted"));

        if ((DateTime.UtcNow - SentAt).TotalHours > 24)
            return Result.Failure(
                Error.Validation("Message.DeleteTimeExpired", "Cannot delete message after 24 hours"));

        IsDeleted = true;

        RaiseDomainEvent(new MessageDeletedDomainEvent(Id.Value, ChatRoomId));

        return Result.Success();
    }

    public Result AddReaction(Guid userId, Reaction reaction)
    {
        if (IsDeleted)
            return Result.Failure(
                Error.Validation("Message.CannotReactToDeleted", "Cannot react to deleted message"));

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
            reaction));

        RaiseDomainEvent(new MessageReactedDomainEvent(Id.Value, userId, reaction));

        return Result.Success();
    }

    public Result RemoveReaction(Guid userId)
    {
        var reaction = _reactions.FirstOrDefault(r => r.UserId == userId);
        if (reaction is null)
            return Result.Failure(
                Error.NotFound("Message.ReactionNotFound", "Reaction not found"));

        _reactions.Remove(reaction);

        return Result.Success();
    }
}
