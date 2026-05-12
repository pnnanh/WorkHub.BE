using FileStorage.Application.DTOs;
using FileStorage.Application.Queries.GetFileStatistics;
using FileStorage.Application.Queries.GetRecentFiles;
using FileStorage.Application.ReadStores;
using BuildingBlocks.Pagination;
using FileStorage.Infrastructure.EF;
using Microsoft.EntityFrameworkCore;

namespace FileStorage.Infrastructure.ReadStores;

public sealed class FileStorageReadStore : IFileStorageReadStore
{
    private readonly FileStorageDbContext _context;

    public FileStorageReadStore(FileStorageDbContext context)
    {
        _context = context;
    }

    private static int ResolveFileType(string contentType) => contentType switch
    {
        var ct when ct.StartsWith("image/", StringComparison.OrdinalIgnoreCase) => 1,
        var ct when ct.StartsWith("video/", StringComparison.OrdinalIgnoreCase) => 2,
        var ct when ct.StartsWith("audio/", StringComparison.OrdinalIgnoreCase) => 3,
        var ct when ct is "application/zip"
                      or "application/x-rar-compressed"
                      or "application/x-7z-compressed"
                      or "application/x-tar"
                      or "application/gzip" => 4,
        _ => 0,
    };

    public async Task<List<FileMetadataDto>> GetByUserAsync(
        Guid userId,
        int pageSize,
        int pageNumber,
        CancellationToken cancellationToken = default)
    {
        var files = await _context.FileMetadata
            .Where(f => f.UploadedBy == userId)
            .OrderByDescending(f => f.UploadedAt)
            .ApplyPaging(pageNumber, pageSize)
            .Select(f => new
            {
                f.Id,
                f.FileName,
                f.OriginalFileName,
                f.ContentType,
                f.Size,
                f.UploadedBy,
                f.UploadedAt,
                f.RelatedEntityType,
                f.RelatedEntityId,
                f.AccessControl
            })
            .ToListAsync(cancellationToken);

        return files.Select(f => new FileMetadataDto(
            f.Id.Value,
            f.FileName,
            f.OriginalFileName,
            f.ContentType,
            f.Size,
            f.UploadedBy,
            f.UploadedAt,
            f.RelatedEntityType,
            f.RelatedEntityId,
            f.AccessControl,
            ResolveFileType(f.ContentType)))
            .ToList();
    }

    public async Task<(List<FileMetadataDto> Files, int TotalCount)> GetRecentByUserAsync(
        Guid userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.FileMetadata
            .Where(f => f.UploadedBy == userId);

        var raw = await query
            .OrderByDescending(f => f.UploadedAt)
            .Select(f => new
            {
                f.Id,
                f.FileName,
                f.OriginalFileName,
                f.ContentType,
                f.Size,
                f.UploadedBy,
                f.UploadedAt,
                f.RelatedEntityType,
                f.RelatedEntityId,
                f.AccessControl
            })
            .ToPagedListAsync(pageNumber, pageSize, cancellationToken);

        var dtos = raw.Items.Select(f => new FileMetadataDto(
            f.Id.Value,
            f.FileName,
            f.OriginalFileName,
            f.ContentType,
            f.Size,
            f.UploadedBy,
            f.UploadedAt,
            f.RelatedEntityType,
            f.RelatedEntityId,
            f.AccessControl,
            ResolveFileType(f.ContentType)))
            .ToList();

        return (dtos, raw.TotalCount);
    }

    public async Task<FileMetadataDto?> GetByIdAsync(
        Guid fileId,
        CancellationToken cancellationToken = default)
    {
        var f = await _context.FileMetadata
            .Where(f => f.Id.Value == fileId)
            .Select(f => new
            {
                f.Id,
                f.FileName,
                f.OriginalFileName,
                f.ContentType,
                f.Size,
                f.UploadedBy,
                f.UploadedAt,
                f.RelatedEntityType,
                f.RelatedEntityId,
                f.AccessControl
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (f is null)
            return null;

        return new FileMetadataDto(
            f.Id.Value,
            f.FileName,
            f.OriginalFileName,
            f.ContentType,
            f.Size,
            f.UploadedBy,
            f.UploadedAt,
            f.RelatedEntityType,
            f.RelatedEntityId,
            f.AccessControl,
            ResolveFileType(f.ContentType));
    }

    public async Task<List<FileMetadataDto>> GetByRelatedEntityAsync(
        string entityType,
        Guid entityId,
        CancellationToken cancellationToken = default)
    {
        var files = await _context.FileMetadata
            .Where(f => f.RelatedEntityType == entityType && f.RelatedEntityId == entityId)
            .OrderByDescending(f => f.UploadedAt)
            .Select(f => new
            {
                f.Id,
                f.FileName,
                f.OriginalFileName,
                f.ContentType,
                f.Size,
                f.UploadedBy,
                f.UploadedAt,
                f.RelatedEntityType,
                f.RelatedEntityId,
                f.AccessControl
            })
            .ToListAsync(cancellationToken);

        return files.Select(f => new FileMetadataDto(
            f.Id.Value,
            f.FileName,
            f.OriginalFileName,
            f.ContentType,
            f.Size,
            f.UploadedBy,
            f.UploadedAt,
            f.RelatedEntityType,
            f.RelatedEntityId,
            f.AccessControl,
            ResolveFileType(f.ContentType)))
            .ToList();
    }

    public async Task<FileStatisticsDto> GetStatisticsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var today = DateTime.UtcNow.Date;

        var stats = await _context.FileMetadata
            .Where(f => f.UploadedBy == userId)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                TotalFiles = g.Count(),
                TotalBytes = g.Sum(f => f.Size),
                Today = g.Count(f => f.UploadedAt >= today)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var byType = await _context.FileMetadata
            .Where(f => f.UploadedBy == userId)
            .GroupBy(f => f.ContentType)
            .Select(g => new { Type = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Type, x => x.Count, cancellationToken);

        var totalBytes = stats?.TotalBytes ?? 0;
        var formatted = totalBytes switch
        {
            >= 1_073_741_824 => $"{totalBytes / 1_073_741_824.0:F2} GB",
            >= 1_048_576 => $"{totalBytes / 1_048_576.0:F2} MB",
            >= 1_024 => $"{totalBytes / 1_024.0:F2} KB",
            _ => $"{totalBytes} B"
        };

        return new FileStatisticsDto(
            TotalFiles: stats?.TotalFiles ?? 0,
            TotalStorageUsedBytes: totalBytes,
            TotalStorageUsedFormatted: formatted,
            FilesUploadedToday: stats?.Today ?? 0,
            FilesByType: byType);
    }
}
