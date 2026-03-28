using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace FileStorage.Application.Queries.GetFileStatistics;

public sealed record GetFileStatisticsQuery(Guid OrganizationId) : IQuery<Result<FileStatisticsDto>>;

public sealed record FileStatisticsDto(
    int TotalFiles,
    long TotalStorageUsedBytes,
    string TotalStorageUsedFormatted,
    int FilesUploadedToday,
    Dictionary<string, int> FilesByType
);
