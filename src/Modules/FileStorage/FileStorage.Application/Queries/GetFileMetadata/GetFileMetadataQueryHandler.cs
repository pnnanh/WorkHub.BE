using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using FileStorage.Application.DTOs;
using FileStorage.Application.ReadStores;

namespace FileStorage.Application.Queries.GetFileMetadata;

internal sealed class GetFileMetadataQueryHandler
    : IQueryHandler<GetFileMetadataQuery, Result<FileMetadataDto>>
{
    private readonly IFileStorageReadStore _readStore;

    public GetFileMetadataQueryHandler(IFileStorageReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<FileMetadataDto>> Handle(
        GetFileMetadataQuery request,
        CancellationToken cancellationToken)
    {
        var dto = await _readStore.GetByIdAsync(request.FileId, cancellationToken);

        if (dto is null)
            return Result<FileMetadataDto>.Failure(
                Error.NotFound(ErrorCodes.FileNotFound, "File not found"));

        return Result<FileMetadataDto>.Success(dto);
    }
}
