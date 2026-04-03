using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using FileStorage.Domain.Aggregates;
using FileStorage.Domain.Repositories;
using FileStorage.Domain.Services;
using SharedKernel.Interfaces;

namespace FileStorage.Application.Commands.ShareFile;

internal sealed class ShareFileCommandHandler : ICommandHandler<ShareFileCommand, Result<ShareFileResult>>
{
    private readonly IFileMetadataRepository _fileMetadataRepository;
    private readonly IFileStorageService _fileStorageService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IFileStorageUnitOfWork _unitOfWork;

    public ShareFileCommandHandler(
        IFileMetadataRepository fileMetadataRepository,
        IFileStorageService fileStorageService,
        ICurrentUserService currentUserService,
        IFileStorageUnitOfWork unitOfWork)
    {
        _fileMetadataRepository = fileMetadataRepository;
        _fileStorageService = fileStorageService;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<ShareFileResult>> Handle(ShareFileCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<ShareFileResult>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var fileMetadata = await _fileMetadataRepository.GetByIdAsync(
            FileMetadataId.From(request.FileId),
            cancellationToken);

        if (fileMetadata is null)
            return Result<ShareFileResult>.Failure(Error.NotFound(ErrorCodes.FileNotFound, "File not found"));

        if (fileMetadata.UploadedBy != currentUserId)
            return Result<ShareFileResult>.Failure(Error.Forbidden(ErrorCodes.FileNotOwner, "Only the file owner can share files"));

        string? publicUrl = null;
        DateTime? expiresAt = null;

        if (request.GeneratePublicLink)
        {
            expiresAt = DateTime.UtcNow.AddMinutes(request.ExpiryMinutes ?? 60);
            var urlResult = await _fileStorageService.GetTemporaryUrlAsync(
                fileMetadata.StoragePath,
                expiresAt.Value,
                cancellationToken);

            if (urlResult.IsSuccess)
                publicUrl = urlResult.Value;
        }

        // In a real implementation, share with specific users would be stored
        var sharedWithUsers = request.UserIds ?? new List<Guid>();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<ShareFileResult>.Success(new ShareFileResult(
            request.FileId,
            publicUrl,
            expiresAt,
            sharedWithUsers
        ));
    }
}
