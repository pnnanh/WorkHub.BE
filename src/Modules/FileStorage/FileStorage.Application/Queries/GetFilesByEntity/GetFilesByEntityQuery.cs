using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using FileStorage.Application.DTOs;

namespace FileStorage.Application.Queries.GetFilesByEntity;

public sealed record GetFilesByEntityQuery(
    string EntityType,
    Guid EntityId) : IQuery<Result<List<FileMetadataDto>>>;
