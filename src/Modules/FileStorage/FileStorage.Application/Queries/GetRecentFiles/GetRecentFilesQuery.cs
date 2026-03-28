using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using FileStorage.Application.DTOs;

namespace FileStorage.Application.Queries.GetRecentFiles;

public sealed record GetRecentFilesQuery(
    int PageSize,
    int PageNumber) : IQuery<Result<RecentFilesResult>>;

public sealed record RecentFilesResult(
    List<FileMetadataDto> Files,
    int TotalCount,
    int PageNumber,
    int PageSize
);
