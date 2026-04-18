using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using FileStorage.Domain.Aggregates;
using FileStorage.Domain.Repositories;
using SharedKernel.Interfaces;

namespace FileStorage.Application.Commands.RestoreFile;

internal sealed class RestoreFileCommandHandler : ICommandHandler<RestoreFileCommand, Result>
{
    private readonly IFileMetadataRepository _fileMetadataRepository;
    private readonly IFileStorageUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUserService;

    public RestoreFileCommandHandler(
        IFileMetadataRepository fileMetadataRepository,
        IFileStorageUnitOfWork unitOfWork,
        ICurrentUserService currentUserService)
    {
        _fileMetadataRepository = fileMetadataRepository;
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
    }

    public async Task<Result> Handle(RestoreFileCommand request, CancellationToken cancellationToken)
    {
        // IgnoreQueryFilters to find soft-deleted file
        var fileMetadata = await _fileMetadataRepository
            .GetByIdIncludingDeletedAsync(FileMetadataId.From(request.FileId), cancellationToken);

        if (fileMetadata is null)
            return Result.Failure(Error.NotFound(ErrorCodes.FileNotFound, "File not found"));

        if (_currentUserService.UserId is not { } userId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var result = fileMetadata.Restore(userId, DateTime.UtcNow);
        if (result.IsFailure)
            return result;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
