using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using FileStorage.Application.DTOs;
using FileStorage.Domain.Aggregates;
using FileStorage.Domain.Repositories;
using FileStorage.Domain.Services;

namespace FileStorage.Application.Queries.DownloadFile;

internal sealed class DownloadFileQueryHandler
    : IQueryHandler<DownloadFileQuery, Result<FileDownloadDto>>
{
    private readonly IFileMetadataRepository _fileMetadataRepository;
    private readonly IFileStorageService _fileStorageService;

    public DownloadFileQueryHandler(
        IFileMetadataRepository fileMetadataRepository,
        IFileStorageService fileStorageService)
    {
        _fileMetadataRepository = fileMetadataRepository;
        _fileStorageService = fileStorageService;
    }

    public async Task<Result<FileDownloadDto>> Handle(
        DownloadFileQuery request,
        CancellationToken cancellationToken)
    {
        var fileMetadata = await _fileMetadataRepository.GetByIdAsync(
            FileMetadataId.From(request.FileId),
            cancellationToken);

        if (fileMetadata is null)
            return Result<FileDownloadDto>.Failure(
                Error.NotFound(ErrorCodes.FileNotFound, "File not found"));

        var fileResult = await _fileStorageService.GetFileAsync(
            fileMetadata.StoragePath,
            cancellationToken);

        if (fileResult.IsFailure)
            return Result<FileDownloadDto>.Failure(fileResult.Error);

        var dto = new FileDownloadDto(
            fileResult.Value,
            fileMetadata.ContentType,
            fileMetadata.OriginalFileName);

        return Result<FileDownloadDto>.Success(dto);
    }
}
