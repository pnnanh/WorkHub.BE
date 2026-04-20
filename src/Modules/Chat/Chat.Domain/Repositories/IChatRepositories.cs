using Chat.Domain.Aggregates;

namespace Chat.Domain.Repositories;

public interface IChatRoomRepository
{
    System.Threading.Tasks.Task<ChatRoom?> GetByIdAsync(ChatRoomId id, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<ChatRoom>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<ChatRoom?> GetDirectRoomAsync(Guid user1Id, Guid user2Id, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task AddAsync(ChatRoom chatRoom, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task UpdateAsync(ChatRoom chatRoom, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task DeleteAsync(ChatRoom chatRoom, CancellationToken cancellationToken = default);
}

public interface IMessageRepository
{
    System.Threading.Tasks.Task<Message?> GetByIdAsync(MessageId id, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<Message>> GetByRoomIdAsync(Guid roomId, int pageSize, Guid? beforeMessageId = null, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<Message>> SearchInRoomAsync(Guid roomId, string searchTerm, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<(List<Message> Messages, int TotalCount)> SearchAsync(Guid roomId, string searchTerm, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    /// <summary>
    /// Find a message by client-provided idempotency key. Returns null when no match.
    /// Used to deduplicate retried sends.
    /// </summary>
    System.Threading.Tasks.Task<Message?> GetByClientMessageIdAsync(Guid clientMessageId, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task AddAsync(Message message, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task UpdateAsync(Message message, CancellationToken cancellationToken = default);
}
