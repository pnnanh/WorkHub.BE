using FileStorage.Domain.Aggregates;

namespace FileStorage.Domain.Repositories;

public interface IFileMetadataRepository
{
    System.Threading.Tasks.Task<FileMetadata?> GetByIdAsync(FileMetadataId id, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<FileMetadata?> GetByIdIncludingDeletedAsync(FileMetadataId id, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<FileMetadata>> GetByUserIdAsync(Guid userId, int pageSize, int pageNumber, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<FileMetadata>> GetByRelatedEntityAsync(string entityType, Guid entityId, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<FileMetadata>> GetSoftDeletedBeforeAsync(DateTime cutoffDate, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task AddAsync(FileMetadata fileMetadata, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task UpdateAsync(FileMetadata fileMetadata, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task DeleteAsync(FileMetadata fileMetadata, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task HardDeleteAsync(FileMetadata fileMetadata, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<(List<FileMetadata> Files, int TotalCount)> GetRecentByUserAsync(Guid userId, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
}
