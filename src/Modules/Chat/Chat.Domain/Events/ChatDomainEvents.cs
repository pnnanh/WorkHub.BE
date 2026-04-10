using BuildingBlocks.Domain;
using SharedKernel.Domain.Enums;

namespace Chat.Domain.Events;

public sealed record ChatRoomCreatedDomainEvent(
    Guid ChatRoomId,
    string? Name,
    ChatRoomType Type,
    Guid CreatorId,
    List<Guid> MemberIds) : DomainEvent;

public sealed record RoomMemberAddedDomainEvent(
    Guid ChatRoomId,
    Guid UserId) : DomainEvent;

public sealed record RoomMemberRemovedDomainEvent(
    Guid ChatRoomId,
    Guid UserId) : DomainEvent;

public sealed record MemberLeftRoomDomainEvent(
    Guid ChatRoomId,
    Guid UserId) : DomainEvent;

public sealed record MessageSentDomainEvent(
    Guid MessageId,
    Guid ChatRoomId,
    Guid SenderId,
    string Content) : DomainEvent;

public sealed record MessageEditedDomainEvent(
    Guid MessageId,
    Guid ChatRoomId,
    string NewContent) : DomainEvent;

public sealed record MessageDeletedDomainEvent(
    Guid MessageId,
    Guid ChatRoomId) : DomainEvent;

public sealed record MessageReactedDomainEvent(
    Guid MessageId,
    Guid UserId,
    Reaction Reaction) : DomainEvent;

public sealed record MessagesReadDomainEvent(
    Guid ChatRoomId,
    Guid UserId,
    Guid LastReadMessageId) : DomainEvent;

public sealed record RoomCreatorTransferredDomainEvent(
    Guid ChatRoomId,
    Guid OldCreatorId,
    Guid NewCreatorId) : DomainEvent;

public sealed record MemberRoleChangedDomainEvent(
    Guid ChatRoomId,
    Guid UserId,
    RoomMemberRole NewRole) : DomainEvent;

public sealed record ChatRoomUpdatedDomainEvent(
    Guid ChatRoomId,
    string? NewName) : DomainEvent;

public sealed record ChatRoomDeletedDomainEvent(
    Guid ChatRoomId,
    Guid DeletedById) : DomainEvent;

public sealed record MessagePinnedDomainEvent(
    Guid MessageId,
    Guid ChatRoomId,
    Guid PinnedById) : DomainEvent;

public sealed record MessageUnpinnedDomainEvent(
    Guid MessageId,
    Guid ChatRoomId) : DomainEvent;

public sealed record RoomMutedDomainEvent(
    Guid ChatRoomId,
    Guid UserId,
    DateTime? MutedUntil) : DomainEvent;

public sealed record RoomUnmutedDomainEvent(
    Guid ChatRoomId,
    Guid UserId) : DomainEvent;

public sealed record UsersMentionedDomainEvent(
    Guid MessageId,
    Guid ChatRoomId,
    Guid SenderId,
    List<Guid> MentionedUserIds) : DomainEvent;
