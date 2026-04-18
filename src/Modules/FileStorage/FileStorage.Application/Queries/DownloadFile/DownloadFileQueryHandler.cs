using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using FileStorage.Application.DTOs;
using FileStorage.Application.Services;
using FileStorage.Domain.Aggregates;
using FileStorage.Domain.Repositories;
using FileStorage.Domain.Services;
using SharedKernel.Interfaces;

namespace FileStorage.Application.Queries.DownloadFile;

internal sealed class DownloadFileQueryHandler
    : IQueryHandler<DownloadFileQuery, Result<FileDownloadDto>>
{
    private readonly IFileMetadataRepository _fileMetadataRepository;
    private readonly IFileStorageService _fileStorageService;
    private readonly IFileAccessService _fileAccessService;
    private readonly ICurrentUserService _currentUserService;

    public DownloadFileQueryHandler(
        IFileMetadataRepository fileMetadataRepository,
        IFileStorageService fileStorageService,
        IFileAccessService fileAccessService,
        ICurrentUserService currentUserService)
    {
        _fileMetadataRepository = fileMetadataRepository;
        _fileStorageService = fileStorageService;
        _fileAccessService = fileAccessService;
        _currentUserService = currentUserService;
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

        // ── Access control check ──
        if (fileMetadata.IsDeleted)
            return Result<FileDownloadDto>.Failure(
                Error.NotFound(ErrorCodes.FileNotFound, "File not found"));

        if (_currentUserService.UserId is not { } userId)
            return Result<FileDownloadDto>.Failure(
                Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var canAccess = await _fileAccessService.CanUserAccessFileAsync(
            fileMetadata, userId, cancellationToken);

        if (!canAccess)
            return Result<FileDownloadDto>.Failure(
                Error.Forbidden(ErrorCodes.FileAccessDenied, "Access denied"));
        // ── End access control ──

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
