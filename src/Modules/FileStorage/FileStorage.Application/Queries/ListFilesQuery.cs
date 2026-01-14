using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using FileStorage.Application.DTOs;

namespace FileStorage.Application.Queries;

public sealed record ListFilesQuery(
    int PageSize,
    int PageNumber) : IQuery<Result<List<FileMetadataDto>>>;
