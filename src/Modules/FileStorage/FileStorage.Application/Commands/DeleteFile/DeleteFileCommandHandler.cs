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

        // Soft delete — physical file stays on disk for 7 days
        var result = fileMetadata.SoftDelete(currentUserId, DateTime.UtcNow);
        if (result.IsFailure)
            return result;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
