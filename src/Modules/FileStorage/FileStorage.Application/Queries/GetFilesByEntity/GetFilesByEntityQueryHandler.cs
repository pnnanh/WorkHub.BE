using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using FileStorage.Application.DTOs;
using FileStorage.Application.ReadStores;

namespace FileStorage.Application.Queries.GetFilesByEntity;

internal sealed class GetFilesByEntityQueryHandler
    : IQueryHandler<GetFilesByEntityQuery, Result<List<FileMetadataDto>>>
{
    private readonly IFileStorageReadStore _readStore;

    public GetFilesByEntityQueryHandler(IFileStorageReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<List<FileMetadataDto>>> Handle(
        GetFilesByEntityQuery request,
        CancellationToken cancellationToken)
    {
        var dtos = await _readStore.GetByRelatedEntityAsync(
            request.EntityType,
            request.EntityId,
            cancellationToken);

        return Result<List<FileMetadataDto>>.Success(dtos);
    }
}
