using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using FileStorage.Application.DTOs;
using FileStorage.Application.Services;
using FileStorage.Domain.Aggregates;
using FileStorage.Domain.Repositories;
using SharedKernel.Interfaces;

namespace FileStorage.Application.Queries.GetFileMetadata;

internal sealed class GetFileMetadataQueryHandler
    : IQueryHandler<GetFileMetadataQuery, Result<FileMetadataDto>>
{
    private readonly IFileMetadataRepository _fileMetadataRepository;
    private readonly IFileAccessService _fileAccessService;
    private readonly ICurrentUserService _currentUserService;

    public GetFileMetadataQueryHandler(
        IFileMetadataRepository fileMetadataRepository,
        IFileAccessService fileAccessService,
        ICurrentUserService currentUserService)
    {
        _fileMetadataRepository = fileMetadataRepository;
        _fileAccessService = fileAccessService;
        _currentUserService = currentUserService;
    }

    public async Task<Result<FileMetadataDto>> Handle(
        GetFileMetadataQuery request,
        CancellationToken cancellationToken)
    {
        var fileMetadata = await _fileMetadataRepository.GetByIdAsync(
            FileMetadataId.From(request.FileId),
            cancellationToken);

        if (fileMetadata is null || fileMetadata.IsDeleted)
            return Result<FileMetadataDto>.Failure(
                Error.NotFound(ErrorCodes.FileNotFound, "File not found"));

        if (_currentUserService.UserId is not { } userId)
            return Result<FileMetadataDto>.Failure(
                Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var canAccess = await _fileAccessService.CanUserAccessFileAsync(fileMetadata, userId, cancellationToken);
        if (!canAccess)
            return Result<FileMetadataDto>.Failure(
                Error.Forbidden(ErrorCodes.FileAccessDenied, "Access denied"));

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
            fileMetadata.AccessControl,
            ResolveFileType(fileMetadata.ContentType));

        return Result<FileMetadataDto>.Success(dto);
    }

    private static int ResolveFileType(string contentType) => contentType switch
    {
        var ct when ct.StartsWith("image/", StringComparison.OrdinalIgnoreCase) => 1,
        var ct when ct.StartsWith("video/", StringComparison.OrdinalIgnoreCase) => 2,
        var ct when ct.StartsWith("audio/", StringComparison.OrdinalIgnoreCase) => 3,
        var ct when ct is "application/zip"
                      or "application/x-rar-compressed"
                      or "application/x-7z-compressed"
                      or "application/x-tar"
                      or "application/gzip" => 4,
        _ => 0,
    };
}
