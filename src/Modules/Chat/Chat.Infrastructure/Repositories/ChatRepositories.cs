using Chat.Domain.Aggregates;
using Chat.Domain.Repositories;
using Chat.Infrastructure.EF;
using BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using ChatRoomAggregate = Chat.Domain.Aggregates.ChatRoom;
using MessageAggregate = Chat.Domain.Aggregates.Message;

namespace Chat.Infrastructure.Repositories;

public sealed class ChatRoomRepository : EfRepositoryBase<ChatRoomAggregate, ChatDbContext>, IChatRoomRepository
{
    public ChatRoomRepository(ChatDbContext context) : base(context) { }

    public async System.Threading.Tasks.Task<ChatRoomAggregate?> GetByIdAsync(
        ChatRoomId id,
        CancellationToken cancellationToken = default)
    {
        return await _context.ChatRooms
            .Include("_members")
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async System.Threading.Tasks.Task<List<ChatRoomAggregate>> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.ChatRooms
            .Include("_members")
            .Where(r => _context.RoomMembers.Any(m =>
                Microsoft.EntityFrameworkCore.EF.Property<Guid>(m, "ChatRoomId_FK") == Microsoft.EntityFrameworkCore.EF.Property<Guid>(r, "Id_Guid") &&
                m.UserId == userId))
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task<ChatRoomAggregate?> GetDirectRoomAsync(
        Guid user1Id,
        Guid user2Id,
        CancellationToken cancellationToken = default)
    {
        return await _context.ChatRooms
            .Include("_members")
            .Where(r => r.Type == SharedKernel.Domain.Enums.ChatRoomType.Direct)
            .Where(r => _context.RoomMembers
                .Where(m => Microsoft.EntityFrameworkCore.EF.Property<Guid>(m, "ChatRoomId_FK") == Microsoft.EntityFrameworkCore.EF.Property<Guid>(r, "Id_Guid"))
                .Count(m => m.UserId == user1Id || m.UserId == user2Id) == 2)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public System.Threading.Tasks.Task AddAsync(
        ChatRoomAggregate chatRoom,
        CancellationToken cancellationToken = default)
        => AddEntityAsync(chatRoom, cancellationToken);

    public System.Threading.Tasks.Task UpdateAsync(
        ChatRoomAggregate chatRoom,
        CancellationToken cancellationToken = default)
        => UpdateEntityAsync(chatRoom);

    public System.Threading.Tasks.Task DeleteAsync(
        ChatRoomAggregate chatRoom,
        CancellationToken cancellationToken = default)
    {
        _context.ChatRooms.Remove(chatRoom);
        return System.Threading.Tasks.Task.CompletedTask;
    }
}

public sealed class MessageRepository : EfRepositoryBase<MessageAggregate, ChatDbContext>, IMessageRepository
{
    public MessageRepository(ChatDbContext context) : base(context) { }

    public async System.Threading.Tasks.Task<MessageAggregate?> GetByIdAsync(
        MessageId id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Messages
            .Include("_reactions")
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
    }

    public async System.Threading.Tasks.Task<List<MessageAggregate>> GetByRoomIdAsync(
        Guid roomId,
        int pageSize,
        Guid? beforeMessageId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Messages
            .Include("_reactions")
            .Where(m => m.ChatRoomId == roomId)
            .OrderByDescending(m => m.SentAt);

        if (beforeMessageId.HasValue)
        {
            var beforeMessage = await _context.Messages
                .FirstOrDefaultAsync(m => m.Id == MessageId.From(beforeMessageId.Value), cancellationToken);

            if (beforeMessage != null)
            {
                query = (IOrderedQueryable<MessageAggregate>)query.Where(m => m.SentAt < beforeMessage.SentAt);
            }
        }

        return await query.Take(pageSize).ToListAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task<List<MessageAggregate>> SearchInRoomAsync(
        Guid roomId,
        string searchTerm,
        CancellationToken cancellationToken = default)
    {
        return await _context.Messages
            .Include("_reactions")
            .Where(m => m.ChatRoomId == roomId)
            .Where(m => !m.IsDeleted)
            .Where(m => Microsoft.EntityFrameworkCore.EF.Functions.Like(Microsoft.EntityFrameworkCore.EF.Property<string>(m.Content, "Value"), $"%{searchTerm}%"))
            .OrderByDescending(m => m.SentAt)
            .Take(50)
                        .ToListAsync(cancellationToken);
                }

                public async System.Threading.Tasks.Task<(List<MessageAggregate> Messages, int TotalCount)> SearchAsync(
                    Guid roomId,
                    string searchTerm,
                    int pageNumber,
                    int pageSize,
                    CancellationToken cancellationToken = default)
                {
                    var query = _context.Messages
                        .Include("_reactions")
                        .Where(m => m.ChatRoomId == roomId)
                        .Where(m => !m.IsDeleted)
                        .Where(m => Microsoft.EntityFrameworkCore.EF.Functions.Like(Microsoft.EntityFrameworkCore.EF.Property<string>(m.Content, "Value"), $"%{searchTerm}%"));

                    var totalCount = await query.CountAsync(cancellationToken);

                    var messages = await query
                        .OrderByDescending(m => m.SentAt)
                        .Skip((pageNumber - 1) * pageSize)
                        .Take(pageSize)
                        .ToListAsync(cancellationToken);

                    return (messages, totalCount);
                }

                public System.Threading.Tasks.Task AddAsync(
                    MessageAggregate message,
                    CancellationToken cancellationToken = default)
                    => AddEntityAsync(message, cancellationToken);

                public System.Threading.Tasks.Task UpdateAsync(
                    MessageAggregate message,
                    CancellationToken cancellationToken = default)
                    => UpdateEntityAsync(message);

                public async System.Threading.Tasks.Task<MessageAggregate?> GetByClientMessageIdAsync(
                    Guid clientMessageId,
                    CancellationToken cancellationToken = default)
                {
                    return await _context.Messages
                        .Include("_reactions")
                        .FirstOrDefaultAsync(m => m.ClientMessageId == clientMessageId, cancellationToken);
                }
            }
