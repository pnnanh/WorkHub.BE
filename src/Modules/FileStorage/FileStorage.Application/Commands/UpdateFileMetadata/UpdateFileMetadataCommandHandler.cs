using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using FileStorage.Domain.Aggregates;
using FileStorage.Domain.Repositories;
using SharedKernel.Interfaces;

namespace FileStorage.Application.Commands.UpdateFileMetadata;

internal sealed class UpdateFileMetadataCommandHandler : ICommandHandler<UpdateFileMetadataCommand, Result>
{
    private readonly IFileMetadataRepository _fileMetadataRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IFileStorageUnitOfWork _unitOfWork;

    public UpdateFileMetadataCommandHandler(
        IFileMetadataRepository fileMetadataRepository,
        ICurrentUserService currentUserService,
        IFileStorageUnitOfWork unitOfWork)
    {
        _fileMetadataRepository = fileMetadataRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(UpdateFileMetadataCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var fileMetadata = await _fileMetadataRepository.GetByIdAsync(
            FileMetadataId.From(request.FileId),
            cancellationToken);

        if (fileMetadata is null)
            return Result.Failure(Error.NotFound(ErrorCodes.FileNotFound, "File not found"));

        if (fileMetadata.UploadedBy != currentUserId)
            return Result.Failure(Error.Forbidden(ErrorCodes.FileNotOwner, "Only the file owner can update metadata"));

        if (!string.IsNullOrWhiteSpace(request.NewFileName))
        {
            var fileNameResult = fileMetadata.UpdateFileName(request.NewFileName);
            if (fileNameResult.IsFailure)
                return fileNameResult;
        }

        if (request.AccessControl.HasValue)
        {
            var accessControlResult = fileMetadata.UpdateAccessControl(request.AccessControl.Value);
            if (accessControlResult.IsFailure)
                return accessControlResult;
        }

        await _fileMetadataRepository.UpdateAsync(fileMetadata, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
