using BuildingBlocks.Domain;
using BuildingBlocks.Persistence;
using BuildingBlocks.Results;
using Chat.Domain.Entities;
using Chat.Domain.Events;
using SharedKernel.Domain.Enums;

namespace Chat.Domain.Aggregates;

public sealed class ChatRoom : AggregateRoot<ChatRoomId>, IOrganizationScoped
{
    private readonly List<RoomMember> _members = new();

    public string? Name { get; private set; }
    public ChatRoomType Type { get; private set; }
    public Guid CreatorId { get; private set; }
    public Guid OrganizationId { get; private set; }
    public new DateTime CreatedAt { get; private set; }
    public IReadOnlyCollection<RoomMember> Members => _members.AsReadOnly();

    private ChatRoom() { } // EF Core

    private ChatRoom(
        ChatRoomId id,
        string? name,
        ChatRoomType type,
        Guid creatorId,
        Guid organizationId,
        DateTime utcNow) : base(id)
    {
        Name = name;
        Type = type;
        CreatorId = creatorId;
        OrganizationId = organizationId;
        CreatedAt = utcNow;
    }

    public static Result<ChatRoom> Create(
        string? name,
        ChatRoomType type,
        Guid creatorId,
        List<Guid> memberIds,
        Guid organizationId,
        DateTime utcNow)
    {
        // Validation
        if (type == ChatRoomType.Direct && memberIds.Count != 2)
            return Result<ChatRoom>.Failure(
                Error.Validation(ErrorCodes.ChatRoomDirectRoomMembers, "Direct chat must have exactly 2 members"));

        if (type == ChatRoomType.Group && memberIds.Count < 2)
            return Result<ChatRoom>.Failure(
                Error.Validation(ErrorCodes.ChatRoomGroupMinMembers, "Group chat must have at least 2 members"));

        if (type == ChatRoomType.Group && string.IsNullOrWhiteSpace(name))
            return Result<ChatRoom>.Failure(
                Error.Validation(ErrorCodes.ChatRoomGroupNameRequired, "Group chat must have a name"));

        if (!string.IsNullOrWhiteSpace(name) && name.Length > 100)
            return Result<ChatRoom>.Failure(
                Error.Validation(ErrorCodes.ChatRoomNameTooLong, "Room name cannot exceed 100 characters"));

        var id = ChatRoomId.New();
        var chatRoom = new ChatRoom(id, name, type, creatorId, organizationId, utcNow);

        // Add creator as Creator role
        chatRoom._members.Add(new RoomMember(
            Guid.NewGuid(),
            id.Value,
            creatorId,
            RoomMemberRole.Creator,
            utcNow));

        // Add other members
        foreach (var memberId in memberIds.Where(m => m != creatorId).Distinct())
        {
            chatRoom._members.Add(new RoomMember(
                Guid.NewGuid(),
                id.Value,
                memberId,
                RoomMemberRole.Member,
                utcNow));
        }

        chatRoom.RaiseDomainEvent(new ChatRoomCreatedDomainEvent(
            id.Value,
            name,
            type,
            creatorId,
            memberIds));

        return Result<ChatRoom>.Success(chatRoom);
    }

    public Result AddMember(Guid userId, DateTime utcNow)
    {
        if (Type == ChatRoomType.Direct)
            return Result.Failure(
                Error.Validation(ErrorCodes.ChatRoomCannotAddToDirectChat, "Cannot add members to direct chat"));

        if (_members.Any(m => m.UserId == userId))
            return Result.Failure(
                Error.Validation(ErrorCodes.ChatRoomMemberAlreadyExists, "User is already a member"));

        _members.Add(new RoomMember(
            Guid.NewGuid(),
            Id.Value,
            userId,
            RoomMemberRole.Member,
            utcNow));

        RaiseDomainEvent(new RoomMemberAddedDomainEvent(Id.Value, userId));

        return Result.Success();
    }

    public Result RemoveMember(Guid userId)
    {
        if (Type == ChatRoomType.Direct)
            return Result.Failure(
                Error.Validation(ErrorCodes.ChatRoomCannotRemoveFromDirectChat, "Cannot remove members from direct chat"));

        if (userId == CreatorId)
            return Result.Failure(
                Error.Validation(ErrorCodes.ChatRoomCannotRemoveCreator, "Cannot remove the creator"));

        var member = _members.FirstOrDefault(m => m.UserId == userId);
        if (member is null)
            return Result.Failure(
                Error.NotFound(ErrorCodes.ChatRoomMemberNotFound, "Member not found"));

        _members.Remove(member);

        RaiseDomainEvent(new RoomMemberRemovedDomainEvent(Id.Value, userId));

        return Result.Success();
    }

    public Result UpdateLastRead(Guid userId, Guid messageId)
    {
        var member = _members.FirstOrDefault(m => m.UserId == userId);
        if (member is null)
            return Result.Failure(
                Error.NotFound(ErrorCodes.ChatRoomMemberNotFound, "Member not found"));

        member.UpdateLastRead(messageId);

        RaiseDomainEvent(new MessagesReadDomainEvent(Id.Value, userId, messageId));

        return Result.Success();
    }

    public bool IsMember(Guid userId)
    {
        return _members.Any(m => m.UserId == userId);
    }

    public Result Leave(Guid userId)
    {
        // Cannot leave if creator
        if (userId == CreatorId)
            return Result.Failure(
                Error.Validation(ErrorCodes.ChatRoomCreatorCannotLeave, "Creator cannot leave the room. Transfer leadership first."));

        var member = _members.FirstOrDefault(m => m.UserId == userId);
        if (member is null)
            return Result.Failure(
                Error.NotFound(ErrorCodes.ChatRoomMemberNotFound, "User is not a member of this room"));

        _members.Remove(member);

        RaiseDomainEvent(new MemberLeftRoomDomainEvent(Id.Value, userId));

        return Result.Success();
    }

    public Result CanAddMember(Guid requestingUserId)
    {
        // Only Creator or Admin can add members
        var member = _members.FirstOrDefault(m => m.UserId == requestingUserId);
        if (member is null)
            return Result.Failure(
                Error.Validation(ErrorCodes.ChatRoomNotMember, "User is not a member"));

        if (member.Role != RoomMemberRole.Creator && member.Role != RoomMemberRole.Admin)
            return Result.Failure(
                Error.Validation(ErrorCodes.ChatRoomInsufficientPermission, "Only creators and admins can add members"));

        return Result.Success();
    }

    public Result CanRemoveMember(Guid requestingUserId)
        {
            // Only Creator or Admin can remove members
            var member = _members.FirstOrDefault(m => m.UserId == requestingUserId);
            if (member is null)
                return Result.Failure(
                    Error.Validation(ErrorCodes.ChatRoomNotMember, "User is not a member"));

            if (member.Role != RoomMemberRole.Creator && member.Role != RoomMemberRole.Admin)
                return Result.Failure(
                    Error.Validation(ErrorCodes.ChatRoomInsufficientPermission, "Only creators and admins can remove members"));

            return Result.Success();
        }

        public Result TransferCreator(Guid currentUserId, Guid newCreatorId)
        {
            if (Type == ChatRoomType.Direct)
                return Result.Failure(
                    Error.Validation(ErrorCodes.ChatRoomCannotTransferInDirectChat, "Cannot transfer creator in direct chat"));

            if (currentUserId != CreatorId)
                return Result.Failure(
                    Error.Forbidden(ErrorCodes.ChatRoomNotCreator, "Only the current creator can transfer ownership"));

            if (currentUserId == newCreatorId)
                return Result.Failure(
                    Error.Validation(ErrorCodes.ChatRoomCannotTransferToSelf, "Cannot transfer to yourself"));

            var newCreatorMember = _members.FirstOrDefault(m => m.UserId == newCreatorId);
            if (newCreatorMember is null)
                return Result.Failure(
                    Error.Validation(ErrorCodes.ChatRoomNewCreatorNotMember, "New creator must be a member of the room"));

            var currentCreatorMember = _members.FirstOrDefault(m => m.UserId == currentUserId);
            if (currentCreatorMember is not null)
            {
                currentCreatorMember.UpdateRole(RoomMemberRole.Admin);
            }

            newCreatorMember.UpdateRole(RoomMemberRole.Creator);
            CreatorId = newCreatorId;

            RaiseDomainEvent(new RoomCreatorTransferredDomainEvent(Id.Value, currentUserId, newCreatorId));

            return Result.Success();
        }

        public Result ChangeMemberRole(Guid requestingUserId, Guid targetUserId, RoomMemberRole newRole)
        {
            if (Type == ChatRoomType.Direct)
                return Result.Failure(
                    Error.Validation(ErrorCodes.ChatRoomCannotChangeRoleInDirectChat, "Cannot change roles in direct chat"));

            if (requestingUserId != CreatorId)
                return Result.Failure(
                    Error.Forbidden(ErrorCodes.ChatRoomOnlyCreatorCanChangeRole, "Only the creator can change member roles"));

            if (targetUserId == CreatorId)
                return Result.Failure(
                    Error.Validation(ErrorCodes.ChatRoomCannotChangeCreatorRole, "Cannot change the creator's role"));

            if (newRole == RoomMemberRole.Creator)
                return Result.Failure(
                    Error.Validation(ErrorCodes.ChatRoomUseTransferForCreator, "Use transfer creator to change creator"));

            var targetMember = _members.FirstOrDefault(m => m.UserId == targetUserId);
            if (targetMember is null)
                return Result.Failure(
                    Error.NotFound(ErrorCodes.ChatRoomMemberNotFound, "Member not found"));

            targetMember.UpdateRole(newRole);

            RaiseDomainEvent(new MemberRoleChangedDomainEvent(Id.Value, targetUserId, newRole));

            return Result.Success();
        }

        public Result UpdateDetails(Guid requestingUserId, string? newName)
        {
            if (Type == ChatRoomType.Direct)
                return Result.Failure(
                    Error.Validation(ErrorCodes.ChatRoomCannotUpdateDirectChat, "Cannot update direct chat details"));

            var member = _members.FirstOrDefault(m => m.UserId == requestingUserId);
            if (member is null)
                return Result.Failure(
                    Error.Validation(ErrorCodes.ChatRoomNotMember, "User is not a member"));

            if (member.Role != RoomMemberRole.Creator && member.Role != RoomMemberRole.Admin)
                return Result.Failure(
                    Error.Forbidden(ErrorCodes.ChatRoomInsufficientPermission, "Only creators and admins can update room details"));

            if (!string.IsNullOrWhiteSpace(newName) && newName.Length > 100)
                return Result.Failure(
                    Error.Validation(ErrorCodes.ChatRoomNameTooLong, "Room name cannot exceed 100 characters"));

            Name = newName;

            RaiseDomainEvent(new ChatRoomUpdatedDomainEvent(Id.Value, newName));

            return Result.Success();
        }

        public Result Delete(Guid requestingUserId)
        {
            if (Type == ChatRoomType.Direct)
                return Result.Failure(
                    Error.Validation(ErrorCodes.ChatRoomCannotDeleteDirectChat, "Cannot delete direct chat"));

            if (requestingUserId != CreatorId)
                return Result.Failure(
                    Error.Forbidden(ErrorCodes.ChatRoomNotCreator, "Only the creator can delete the room"));

            RaiseDomainEvent(new ChatRoomDeletedDomainEvent(Id.Value, requestingUserId));

            return Result.Success();
        }

        public Result MuteForUser(Guid userId, DateTime? mutedUntil)
        {
            var member = _members.FirstOrDefault(m => m.UserId == userId);
            if (member is null)
                return Result.Failure(
                    Error.NotFound(ErrorCodes.ChatRoomMemberNotFound, "Member not found"));

            if (member.IsMuted)
                return Result.Failure(
                    Error.Validation(ErrorCodes.ChatRoomMemberAlreadyMuted, "Room is already muted"));

            member.Mute(mutedUntil);

            RaiseDomainEvent(new RoomMutedDomainEvent(Id.Value, userId, mutedUntil));

            return Result.Success();
        }

        public Result UnmuteForUser(Guid userId)
        {
            var member = _members.FirstOrDefault(m => m.UserId == userId);
            if (member is null)
                return Result.Failure(
                    Error.NotFound(ErrorCodes.ChatRoomMemberNotFound, "Member not found"));

            if (!member.IsMuted)
                return Result.Failure(
                    Error.Validation(ErrorCodes.ChatRoomMemberNotMuted, "Room is not muted"));

            member.Unmute();

            RaiseDomainEvent(new RoomUnmutedDomainEvent(Id.Value, userId));

            return Result.Success();
        }
    }
