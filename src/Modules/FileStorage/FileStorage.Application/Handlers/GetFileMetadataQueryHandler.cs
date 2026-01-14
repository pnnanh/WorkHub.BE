using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using FileStorage.Application.DTOs;
using FileStorage.Application.Queries;
using FileStorage.Domain.Aggregates;
using FileStorage.Domain.Repositories;

namespace FileStorage.Application.Handlers;

internal sealed class GetFileMetadataQueryHandler
    : IQueryHandler<GetFileMetadataQuery, Result<FileMetadataDto>>
{
    private readonly IFileMetadataRepository _fileMetadataRepository;

    public GetFileMetadataQueryHandler(IFileMetadataRepository fileMetadataRepository)
    {
        _fileMetadataRepository = fileMetadataRepository;
    }

    public async Task<Result<FileMetadataDto>> Handle(
        GetFileMetadataQuery request,
        CancellationToken cancellationToken)
    {
        var fileMetadata = await _fileMetadataRepository.GetByIdAsync(
            FileMetadataId.From(request.FileId),
            cancellationToken);

        if (fileMetadata is null)
            return Result<FileMetadataDto>.Failure(
                Error.NotFound("File.NotFound", "File not found"));

        var dto = new FileMetadataDto(
            fileMetadata.Id.Value,
            fileMetadata.FileName,
            fileMetadata.OriginalFileName,
            fileMetadata.ContentType,
            fileMetadata.Size,
            fileMetadata.UploadedBy,
            fileMetadata.UploadedAt,
            fileMetadata.RelatedEntityType,
            fileMetadata.RelatedEntityId,
            fileMetadata.AccessControl);

        return Result<FileMetadataDto>.Success(dto);
    }
}
