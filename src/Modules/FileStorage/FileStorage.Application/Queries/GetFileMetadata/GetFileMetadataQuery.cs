using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace FileStorage.Application.Queries.GetFileMetadata;

public sealed record GetFileMetadataQuery(Guid FileId) : IQuery<Result<FileMetadataDto>>;
