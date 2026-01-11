using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using FileStorage.Application.DTOs;

namespace FileStorage.Application.Queries;

public sealed record GetFileMetadataQuery(Guid FileId) : IQuery<Result<FileMetadataDto>>;
