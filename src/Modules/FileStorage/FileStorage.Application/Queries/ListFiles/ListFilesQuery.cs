using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using FileStorage.Application.DTOs;

namespace FileStorage.Application.Queries.ListFiles;

public sealed record ListFilesQuery(
    int PageSize,
    int PageNumber) : IQuery<Result<List<FileMetadataDto>>>;
