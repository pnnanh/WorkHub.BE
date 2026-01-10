using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace FileStorage.Application.Queries.ListFiles;

public sealed record ListFilesQuery(
    int PageSize,
    int PageNumber) : IQuery<Result<List<FileStorage.Application.Queries.GetFileMetadata.FileMetadataDto>>>;
