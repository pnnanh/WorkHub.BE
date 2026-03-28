using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using FileStorage.Application.DTOs;

namespace FileStorage.Application.Queries.GetFileMetadata;

public sealed record GetFileMetadataQuery(Guid FileId) : IQuery<Result<FileMetadataDto>>;
