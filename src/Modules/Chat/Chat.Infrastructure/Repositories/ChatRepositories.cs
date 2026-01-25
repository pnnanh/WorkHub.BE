using Chat.Domain.Aggregates;
using Chat.Domain.Repositories;
using Chat.Infrastructure.EF;
using Microsoft.EntityFrameworkCore;
using ChatRoomAggregate = Chat.Domain.Aggregates.ChatRoom;
using MessageAggregate = Chat.Domain.Aggregates.Message;

namespace Chat.Infrastructure.Repositories;

public sealed class ChatRoomRepository : IChatRoomRepository
{
    private readonly ChatDbContext _context;

    public ChatRoomRepository(ChatDbContext context)
    {
        _context = context;
    }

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

    public async System.Threading.Tasks.Task AddAsync(
        ChatRoomAggregate chatRoom,
        CancellationToken cancellationToken = default)
    {
        await _context.ChatRooms.AddAsync(chatRoom, cancellationToken);
    }

    public System.Threading.Tasks.Task UpdateAsync(
        ChatRoomAggregate chatRoom,
        CancellationToken cancellationToken = default)
    {
        _context.ChatRooms.Update(chatRoom);
        return System.Threading.Tasks.Task.CompletedTask;
    }
}

public sealed class MessageRepository : IMessageRepository
{
    private readonly ChatDbContext _context;

    public MessageRepository(ChatDbContext context)
    {
        _context = context;
    }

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

                public async System.Threading.Tasks.Task AddAsync(
                    MessageAggregate message,
                    CancellationToken cancellationToken = default)
                {
                    await _context.Messages.AddAsync(message, cancellationToken);
                }

                public System.Threading.Tasks.Task UpdateAsync(
                    MessageAggregate message,
                    CancellationToken cancellationToken = default)
                {
                    _context.Messages.Update(message);
                    return System.Threading.Tasks.Task.CompletedTask;
                }
            }
