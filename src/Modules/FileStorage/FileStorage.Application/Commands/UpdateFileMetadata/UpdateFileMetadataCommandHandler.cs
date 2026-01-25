using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using FileStorage.Domain.Aggregates;
using FileStorage.Domain.Repositories;
using SharedKernel.Interfaces;

namespace FileStorage.Application.Commands.UpdateFileMetadata;

internal sealed class UpdateFileMetadataCommandHandler : ICommandHandler<UpdateFileMetadataCommand, Result>
{
    private readonly IFileMetadataRepository _fileMetadataRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateFileMetadataCommandHandler(
        IFileMetadataRepository fileMetadataRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _fileMetadataRepository = fileMetadataRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(UpdateFileMetadataCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

        var fileMetadata = await _fileMetadataRepository.GetByIdAsync(
            FileMetadataId.From(request.FileId),
            cancellationToken);

        if (fileMetadata is null)
            return Result.Failure(Error.NotFound("File.NotFound", "File not found"));

        if (fileMetadata.UploadedBy != currentUserId)
            return Result.Failure(Error.Forbidden("File.NotOwner", "Only the file owner can update metadata"));

        var result = fileMetadata.UpdateFileName(request.NewFileName);
        if (result.IsFailure)
            return result;

        await _fileMetadataRepository.UpdateAsync(fileMetadata, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
