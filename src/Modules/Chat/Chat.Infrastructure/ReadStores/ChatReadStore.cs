using Chat.Application.Queries.GetHistory;
using Chat.Application.Queries.GetRoomMembers;
using Chat.Application.Queries.GetRooms;
using Chat.Application.Queries.SearchMessages;
using Chat.Application.ReadStores;
using BuildingBlocks.Pagination;
using Chat.Infrastructure.EF;
using Microsoft.EntityFrameworkCore;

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
        return await _context.ChatRooms
            .Where(r => r.Members.Any(m => m.UserId == userId))
            .Select(r => new
            {
                Room = r,
                MemberCount = r.Members.Count,
                LastReadMessageId = r.Members
                    .Where(m => m.UserId == userId)
                    .Select(m => m.LastReadMessageId)
                    .FirstOrDefault(),
                LastMessage = _context.Messages
                    .Where(m => m.ChatRoomId == r.Id.Value && !m.IsDeleted)
                    .OrderByDescending(m => m.SentAt)
                    .Select(m => new LastMessageDto(
                        m.Id.Value,
                        m.SenderId,
                        null,
                        m.Content.Value.Length > 100
                            ? m.Content.Value.Substring(0, 100) + "..."
                            : m.Content.Value,
                        m.SentAt))
                    .FirstOrDefault(),
                LastActivityAt = _context.Messages
                    .Where(m => m.ChatRoomId == r.Id.Value)
                    .Max(m => (DateTime?)m.SentAt)
            })
            .OrderByDescending(x => x.LastActivityAt ?? x.Room.CreatedAt)
            .Select(x => new ChatRoomDto(
                x.Room.Id.Value,
                x.Room.Name,
                x.Room.Type,
                x.Room.CreatorId,
                x.MemberCount,
                x.Room.CreatedAt,
                x.LastReadMessageId == null
                    ? _context.Messages.Count(m => m.ChatRoomId == x.Room.Id.Value && !m.IsDeleted)
                    : _context.Messages.Count(m =>
                        m.ChatRoomId == x.Room.Id.Value &&
                        !m.IsDeleted &&
                        m.SentAt > _context.Messages
                            .Where(lm => lm.Id.Value == x.LastReadMessageId.Value)
                            .Select(lm => lm.SentAt)
                            .FirstOrDefault()),
                x.LastMessage))
            .ToListAsync(cancellationToken);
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

        return await query
            .OrderByDescending(m => m.SentAt)
            .Take(pageSize)
            .Select(m => new MessageDto(
                m.Id.Value,
                m.SenderId,
                m.IsDeleted ? "[Deleted]" : m.Content.Value,
                m.IsDeleted ? new List<string>() : m.AttachmentUrls,
                m.SentAt,
                m.EditedAt,
                m.IsDeleted,
                m.Reactions.Select(r => new MessageReactionDto(r.UserId, r.Reaction)).ToList(),
                m.ParentMessageId,
                m.ReplyCount))
            .ToListAsync(cancellationToken);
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

        return await query
            .OrderByDescending(m => m.SentAt)
            .Take(pageSize)
            .Select(m => new MessageDto(
                m.Id.Value,
                m.SenderId,
                m.IsDeleted ? "[Deleted]" : m.Content.Value,
                m.IsDeleted ? new List<string>() : m.AttachmentUrls,
                m.SentAt,
                m.EditedAt,
                m.IsDeleted,
                m.Reactions.Select(r => new MessageReactionDto(r.UserId, r.Reaction)).ToList(),
                m.ParentMessageId,
                m.ReplyCount))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<MessageDto>> GetPinnedMessagesAsync(
        Guid roomId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Messages
            .AsNoTracking()
            .Where(m => m.ChatRoomId == roomId && m.IsPinned && !m.IsDeleted)
            .OrderByDescending(m => m.PinnedAt)
            .Select(m => new MessageDto(
                m.Id.Value,
                m.SenderId,
                m.Content.Value,
                m.AttachmentUrls,
                m.SentAt,
                m.EditedAt,
                m.IsDeleted,
                m.Reactions.Select(r => new MessageReactionDto(r.UserId, r.Reaction)).ToList(),
                m.ParentMessageId,
                m.ReplyCount))
            .ToListAsync(cancellationToken);
    }
}
