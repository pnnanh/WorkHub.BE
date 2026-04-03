using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using FileStorage.Domain.Aggregates;
using FileStorage.Domain.Repositories;
using FileStorage.Domain.Services;
using SharedKernel.Interfaces;

namespace FileStorage.Application.Commands.DeleteFile;

internal sealed class DeleteFileCommandHandler : ICommandHandler<DeleteFileCommand, Result>
{
    private readonly IFileStorageService _fileStorageService;
    private readonly IFileMetadataRepository _fileMetadataRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IFileStorageUnitOfWork _unitOfWork;

    public DeleteFileCommandHandler(
        IFileStorageService fileStorageService,
        IFileMetadataRepository fileMetadataRepository,
        ICurrentUserService currentUserService,
        IFileStorageUnitOfWork unitOfWork)
    {
        _fileStorageService = fileStorageService;
        _fileMetadataRepository = fileMetadataRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(DeleteFileCommand request, CancellationToken cancellationToken)
    {
        var fileMetadata = await _fileMetadataRepository.GetByIdAsync(
            FileMetadataId.From(request.FileId),
            cancellationToken);

        if (fileMetadata is null)
            return Result.Failure(Error.NotFound(ErrorCodes.FileNotFound, "File not found"));

        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        // Only owner can delete
        if (fileMetadata.UploadedBy != currentUserId)
            return Result.Failure(
                Error.Forbidden(ErrorCodes.FileNotOwner, "Only the owner can delete this file"));

        // Delete physical file
        var deleteResult = await _fileStorageService.DeleteFileAsync(
            fileMetadata.StoragePath,
            cancellationToken);

        if (deleteResult.IsFailure)
            return deleteResult;

        // Delete metadata
        await _fileMetadataRepository.DeleteAsync(fileMetadata, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
