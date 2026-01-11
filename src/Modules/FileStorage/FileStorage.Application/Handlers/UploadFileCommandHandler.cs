using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using FileStorage.Application.Commands;
using FileStorage.Domain.Repositories;
using FileStorage.Domain.Services;
using SharedKernel.Interfaces;
using FileMetadataAggregate = FileStorage.Domain.Aggregates.FileMetadata;

namespace FileStorage.Application.Handlers;

internal sealed class UploadFileCommandHandler : ICommandHandler<UploadFileCommand, Result<Guid>>
{
    private readonly IFileStorageService _fileStorageService;
    private readonly IFileMetadataRepository _fileMetadataRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public UploadFileCommandHandler(
        IFileStorageService fileStorageService,
        IFileMetadataRepository fileMetadataRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _fileStorageService = fileStorageService;
        _fileMetadataRepository = fileMetadataRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(UploadFileCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

        // Validate file
        if (request.File.Length == 0)
            return Result<Guid>.Failure(Error.Validation("File.Empty", "File cannot be empty"));

        if (request.File.Length > 52428800) // 50MB
            return Result<Guid>.Failure(Error.Validation("File.TooLarge", "File size cannot exceed 50MB"));

        // Generate unique file name
        var extension = Path.GetExtension(request.File.FileName);
        var uniqueFileName = $"{Guid.NewGuid()}{extension}";

        // Save file to storage
        using var stream = request.File.OpenReadStream();
        var saveResult = await _fileStorageService.SaveFileAsync(
            stream,
            uniqueFileName,
            request.File.ContentType,
            cancellationToken);

        if (saveResult.IsFailure)
            return Result<Guid>.Failure(saveResult.Error);

        // Create file metadata
        var metadataResult = FileMetadataAggregate.Create(
            uniqueFileName,
            request.File.FileName,
            request.File.ContentType,
            request.File.Length,
            saveResult.Value,
            currentUserId,
            request.RelatedEntityType,
            request.RelatedEntityId,
            request.AccessControl);

        if (metadataResult.IsFailure)
            return Result<Guid>.Failure(metadataResult.Error);

        await _fileMetadataRepository.AddAsync(metadataResult.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(metadataResult.Value.Id.Value);
    }
}
