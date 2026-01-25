using FileStorage.Domain.Aggregates;
using FileStorage.Domain.Repositories;
using FileStorage.Infrastructure.EF;
using Microsoft.EntityFrameworkCore;

namespace FileStorage.Infrastructure.Repositories;

public sealed class FileMetadataRepository : IFileMetadataRepository
{
    private readonly FileStorageDbContext _context;

    public FileMetadataRepository(FileStorageDbContext context)
    {
        _context = context;
    }

    public async System.Threading.Tasks.Task<FileMetadata?> GetByIdAsync(
        FileMetadataId id,
        CancellationToken cancellationToken = default)
    {
        return await _context.FileMetadata
            .FirstOrDefaultAsync(f => f.Id == id, cancellationToken);
    }

    public async System.Threading.Tasks.Task<List<FileMetadata>> GetByUserIdAsync(
        Guid userId,
        int pageSize,
        int pageNumber,
        CancellationToken cancellationToken = default)
    {
        return await _context.FileMetadata
            .Where(f => f.UploadedBy == userId)
            .OrderByDescending(f => f.UploadedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task<List<FileMetadata>> GetByRelatedEntityAsync(
        string entityType,
        Guid entityId,
        CancellationToken cancellationToken = default)
    {
        return await _context.FileMetadata
            .Where(f => f.RelatedEntityType == entityType && f.RelatedEntityId == entityId)
            .OrderByDescending(f => f.UploadedAt)
            .ToListAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task AddAsync(
        FileMetadata fileMetadata,
        CancellationToken cancellationToken = default)
    {
        await _context.FileMetadata.AddAsync(fileMetadata, cancellationToken);
    }

    public System.Threading.Tasks.Task UpdateAsync(
        FileMetadata fileMetadata,
        CancellationToken cancellationToken = default)
    {
        _context.FileMetadata.Update(fileMetadata);
        return System.Threading.Tasks.Task.CompletedTask;
    }

    public System.Threading.Tasks.Task DeleteAsync(
            FileMetadata fileMetadata,
            CancellationToken cancellationToken = default)
        {
            _context.FileMetadata.Remove(fileMetadata);
            return System.Threading.Tasks.Task.CompletedTask;
        }

        public async System.Threading.Tasks.Task<(List<FileMetadata> Files, int TotalCount)> GetRecentByUserAsync(
            Guid userId,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            var query = _context.FileMetadata
                .Where(f => f.UploadedBy == userId)
                .OrderByDescending(f => f.UploadedAt);

            var totalCount = await query.CountAsync(cancellationToken);

            var files = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return (files, totalCount);
        }
    }
