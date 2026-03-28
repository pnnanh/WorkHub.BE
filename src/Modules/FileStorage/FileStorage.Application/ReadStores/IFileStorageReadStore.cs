using FileStorage.Application.DTOs;
using FileStorage.Application.Queries.GetFileStatistics;
using FileStorage.Application.Queries.GetRecentFiles;

namespace FileStorage.Application.ReadStores;

public interface IFileStorageReadStore
{
    Task<List<FileMetadataDto>> GetByUserAsync(
        Guid userId,
        int pageSize,
        int pageNumber,
        CancellationToken cancellationToken = default);

    Task<(List<FileMetadataDto> Files, int TotalCount)> GetRecentByUserAsync(
        Guid userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<FileMetadataDto?> GetByIdAsync(
        Guid fileId,
        CancellationToken cancellationToken = default);

    Task<List<FileMetadataDto>> GetByRelatedEntityAsync(
        string entityType,
        Guid entityId,
        CancellationToken cancellationToken = default);

    Task<FileStatisticsDto> GetStatisticsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
