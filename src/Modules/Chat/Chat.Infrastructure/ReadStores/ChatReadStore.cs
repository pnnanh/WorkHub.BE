using Chat.Application.Queries.GetHistory;
using Chat.Application.Queries.GetRoomMembers;
using Chat.Application.Queries.GetRooms;
using Chat.Application.Queries.SearchMessages;
using Chat.Application.ReadStores;
using BuildingBlocks.Pagination;
using Chat.Infrastructure.EF;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Domain.Enums;

namespace Chat.Infrastructure.ReadStores;

public sealed class ChatReadStore : IChatReadStore
{
    private readonly ChatDbContext _context;

    public ChatReadStore(ChatDbContext context)
    {
        _context = context;
    }

    public async Task<List<ChatRoomDto>> GetRoomsByUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var userRooms = await _context.ChatRooms
            .AsNoTracking()
            .Where(r => r.Members.Any(m => m.UserId == userId))
            .Select(r => new
            {
                RoomId = r.Id.Value,
                r.Name,
                r.Type,
                r.CreatorId,
                r.CreatedAt,
                MemberCount = r.Members.Count,
                Members = r.Members.Select(m => new RoomMemberDto(m.UserId, null, null, m.Role, m.JoinedAt)).ToList(),
                MutedUntil = r.Members
                    .Where(m => m.UserId == userId)
                    .Select(m => m.MutedUntil)
                    .FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);

        if (userRooms.Count == 0)
            return new List<ChatRoomDto>();

        var roomIds = userRooms.Select(x => x.RoomId).ToList();

        var roomStats = await (
            from message in _context.Messages.AsNoTracking()
            join member in _context.RoomMembers.AsNoTracking().Where(rm => rm.UserId == userId)
                on message.ChatRoomId equals member.ChatRoomId
            join lastRead in _context.Messages.AsNoTracking()
                on member.LastReadMessageId equals (Guid?)lastRead.Id.Value into lastReadJoin
            from lastRead in lastReadJoin.DefaultIfEmpty()
            where roomIds.Contains(message.ChatRoomId) && !message.IsDeleted
            group new { message, lastRead } by message.ChatRoomId into grouped
            select new
            {
                RoomId = grouped.Key,
                LastActivityAt = grouped.Max(x => x.message.SentAt),
                UnreadCount = grouped.Count(x => x.lastRead == null || x.message.SentAt > x.lastRead.SentAt)
            })
            .ToDictionaryAsync(x => x.RoomId, cancellationToken);

        var lastMessagesRaw = await (
            from message in _context.Messages.AsNoTracking()
            join latest in (
                from m in _context.Messages.AsNoTracking()
                where roomIds.Contains(m.ChatRoomId) && !m.IsDeleted
                group m by m.ChatRoomId into grouped
                select new
                {
                    RoomId = grouped.Key,
                    SentAt = grouped.Max(x => x.SentAt)
                })
            on new { message.ChatRoomId, message.SentAt } equals new { ChatRoomId = latest.RoomId, latest.SentAt }
            where !message.IsDeleted
            select new
            {
                RoomId = message.ChatRoomId,
                LastMessage = new LastMessageDto(
                    message.Id.Value,
                    message.SenderId,
                    null,
                    message.Content.Value.Length > 100
                        ? message.Content.Value.Substring(0, 100) + "..."
                        : message.Content.Value,
                    message.SentAt)
            })
            .ToListAsync(cancellationToken);

        var lastMessageByRoom = lastMessagesRaw
            .GroupBy(x => x.RoomId)
            .ToDictionary(
                x => x.Key,
                x => x
                    .OrderByDescending(m => m.LastMessage.SentAt)
                    .ThenByDescending(m => m.LastMessage.MessageId)
                    .First()
                    .LastMessage);

        return userRooms
            .OrderByDescending(room => roomStats.TryGetValue(room.RoomId, out var stat)
                ? stat.LastActivityAt
                : room.CreatedAt)
            .Select(room => new ChatRoomDto(
                room.RoomId,
                room.Name,
                room.Type,
                room.CreatorId,
                room.MemberCount,
                room.CreatedAt,
                roomStats.TryGetValue(room.RoomId, out var stat) ? stat.UnreadCount : 0,
                lastMessageByRoom.TryGetValue(room.RoomId, out var lastMessage) ? lastMessage : null,
                room.Members,
                room.MutedUntil))
            .ToList();
    }

    public async Task<List<MessageDto>> GetMessagesByRoomAsync(
        Guid roomId,
        int pageSize,
        Guid? beforeMessageId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Messages
            .Where(m => m.ChatRoomId == roomId);

        if (beforeMessageId.HasValue)
        {
            var beforeMessage = await _context.Messages
                .Where(m => m.Id.Value == beforeMessageId.Value)
                .Select(m => m.SentAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (beforeMessage != default)
                query = query.Where(m => m.SentAt < beforeMessage);
        }

        var messages = await query
            .AsNoTracking()
            .OrderByDescending(m => m.SentAt)
            .Take(pageSize)
            .Select(m => new MessageDto(
                m.Id.Value,
                m.ChatRoomId,
                m.SenderId,
                null,
                null,
                m.IsDeleted ? "[Deleted]" : m.Content.Value,
                m.IsDeleted ? new List<string>() : m.AttachmentUrls,
                m.SentAt,
                m.EditedAt,
                m.EditedAt.HasValue,
                m.IsDeleted,
                m.IsPinned,
                m.PinnedAt,
                new List<MessageReactionDto>(),
                m.ParentMessageId,
                m.ReplyCount))
            .ToListAsync(cancellationToken);

        await FillReactionsAsync(messages, cancellationToken);
        return messages;
    }

    public async Task<ChatRoomDto?> GetRoomAsync(
        Guid roomId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var room = await _context.ChatRooms
            .AsNoTracking()
            .Where(r => r.Id.Value == roomId && r.Members.Any(m => m.UserId == userId))
            .Select(r => new
            {
                RoomId = r.Id.Value,
                r.Name,
                r.Type,
                r.CreatorId,
                r.CreatedAt,
                MemberCount = r.Members.Count,
                Members = r.Members.Select(m => new RoomMemberDto(m.UserId, null, null, m.Role, m.JoinedAt)).ToList(),
                MutedUntil = r.Members
                    .Where(m => m.UserId == userId)
                    .Select(m => m.MutedUntil)
                    .FirstOrDefault(),
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (room is null)
            return null;

        var unreadCount = await GetUnreadCountAsync(roomId, userId, cancellationToken);

        var lastMessage = await _context.Messages
            .AsNoTracking()
            .Where(m => m.ChatRoomId == roomId && !m.IsDeleted)
            .OrderByDescending(m => m.SentAt)
            .Select(m => new LastMessageDto(
                m.Id.Value,
                m.SenderId,
                null,
                m.Content.Value.Length > 100 ? m.Content.Value.Substring(0, 100) + "..." : m.Content.Value,
                m.SentAt))
            .FirstOrDefaultAsync(cancellationToken);

        return new ChatRoomDto(
            room.RoomId,
            room.Name,
            room.Type,
            room.CreatorId,
            room.MemberCount,
            room.CreatedAt,
            unreadCount,
            lastMessage,
            room.Members,
            room.MutedUntil);
    }

    public async Task<(List<SearchMessageDto> Messages, int TotalCount)> SearchMessagesAsync(
        Guid roomId,
        string searchTerm,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Messages
            .Where(m => m.ChatRoomId == roomId && !m.IsDeleted)
            .Where(m => m.Content.Value.Contains(searchTerm));

        var projectedQuery = query
            .OrderByDescending(m => m.SentAt)
            .Select(m => new SearchMessageDto(
                m.Id.Value,
                m.SenderId,
                "Unknown",
                m.Content.Value,
                m.SentAt));

        var pagedMessages = await projectedQuery.ToPagedListAsync(pageNumber, pageSize, cancellationToken);

        return (pagedMessages.Items, pagedMessages.TotalCount);
    }

    public async Task<List<RoomMemberDto>> GetRoomMembersAsync(
        Guid roomId,
        CancellationToken cancellationToken = default)
    {
        return await _context.RoomMembers
            .Where(m => m.ChatRoomId == roomId)
            .Select(m => new RoomMemberDto(
                m.UserId,
                null,
                null,
                m.Role,
                m.JoinedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetUnreadCountAsync(
        Guid roomId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var lastReadMessageId = await _context.RoomMembers
            .Where(m => m.ChatRoomId == roomId && m.UserId == userId)
            .Select(m => m.LastReadMessageId)
            .FirstOrDefaultAsync(cancellationToken);

        var query = _context.Messages
            .Where(m => m.ChatRoomId == roomId && !m.IsDeleted);

        if (lastReadMessageId.HasValue)
        {
            var lastReadSentAt = await _context.Messages
                .Where(m => m.Id.Value == lastReadMessageId.Value)
                .Select(m => m.SentAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (lastReadSentAt != default)
                query = query.Where(m => m.SentAt > lastReadSentAt);
        }

        return await query.CountAsync(cancellationToken);
    }

    public async Task<List<MessageDto>> GetThreadRepliesAsync(
        Guid roomId,
        Guid parentMessageId,
        int pageSize,
        Guid? beforeMessageId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Messages
            .Where(m => m.ChatRoomId == roomId && m.ParentMessageId == parentMessageId);

        if (beforeMessageId.HasValue)
        {
            var beforeMessage = await _context.Messages
                .Where(m => m.Id.Value == beforeMessageId.Value)
                .Select(m => m.SentAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (beforeMessage != default)
                query = query.Where(m => m.SentAt < beforeMessage);
        }

        var messages = await query
            .AsNoTracking()
            .OrderByDescending(m => m.SentAt)
            .Take(pageSize)
            .Select(m => new MessageDto(
                m.Id.Value,
                m.ChatRoomId,
                m.SenderId,
                null,
                null,
                m.IsDeleted ? "[Deleted]" : m.Content.Value,
                m.IsDeleted ? new List<string>() : m.AttachmentUrls,
                m.SentAt,
                m.EditedAt,
                m.EditedAt.HasValue,
                m.IsDeleted,
                m.IsPinned,
                m.PinnedAt,
                new List<MessageReactionDto>(),
                m.ParentMessageId,
                m.ReplyCount))
            .ToListAsync(cancellationToken);

        await FillReactionsAsync(messages, cancellationToken);
        return messages;
    }

    public async Task<List<MessageDto>> GetPinnedMessagesAsync(
        Guid roomId,
        CancellationToken cancellationToken = default)
    {
        var messages = await _context.Messages
            .AsNoTracking()
            .Where(m => m.ChatRoomId == roomId && m.IsPinned && !m.IsDeleted)
            .OrderByDescending(m => m.PinnedAt)
            .Select(m => new MessageDto(
                m.Id.Value,
                m.ChatRoomId,
                m.SenderId,
                null,
                null,
                m.Content.Value,
                m.AttachmentUrls,
                m.SentAt,
                m.EditedAt,
                m.EditedAt.HasValue,
                m.IsDeleted,
                m.IsPinned,
                m.PinnedAt,
                new List<MessageReactionDto>(),
                m.ParentMessageId,
                m.ReplyCount))
            .ToListAsync(cancellationToken);

        await FillReactionsAsync(messages, cancellationToken);
        return messages;
    }

    private async Task FillReactionsAsync(List<MessageDto> messages, CancellationToken cancellationToken)
    {
        if (messages.Count == 0)
            return;

        var messageIds = messages.Select(message => message.Id).ToList();

        var reactions = await _context.MessageReactions
            .AsNoTracking()
            .Where(reaction => messageIds.Contains(Microsoft.EntityFrameworkCore.EF.Property<Guid>(reaction, "MessageId_FK")))
            .Select(reaction => new
            {
                reaction.Id,
                MessageId = Microsoft.EntityFrameworkCore.EF.Property<Guid>(reaction, "MessageId_FK"),
                reaction.UserId,
                reaction.Reaction,
                reaction.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var reactionMap = reactions
            .GroupBy(reaction => reaction.MessageId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .Select(reaction => new MessageReactionDto(reaction.Id, reaction.MessageId, reaction.UserId, null, reaction.Reaction, reaction.CreatedAt))
                    .ToList());

        for (var i = 0; i < messages.Count; i++)
        {
            if (reactionMap.TryGetValue(messages[i].Id, out var messageReactions))
            {
                messages[i] = messages[i] with { Reactions = messageReactions };
            }
        }
    }
}
