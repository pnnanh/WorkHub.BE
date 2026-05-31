using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using FileStorage.Domain.Repositories;
using FileStorage.Domain.Services;
using SharedKernel.Application;
using SharedKernel.Interfaces;
using FileMetadataAggregate = FileStorage.Domain.Aggregates.FileMetadata;

namespace FileStorage.Application.Commands.UploadFile;

internal sealed class UploadFileCommandHandler : ICommandHandler<UploadFileCommand, Result<FileUploadResult>>
{
    private readonly IFileStorageService _fileStorageService;
    private readonly IFileMetadataRepository _fileMetadataRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IFileStorageUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public UploadFileCommandHandler(
        IFileStorageService fileStorageService,
        IFileMetadataRepository fileMetadataRepository,
        ICurrentUserService currentUserService,
        IFileStorageUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _fileStorageService = fileStorageService;
        _fileMetadataRepository = fileMetadataRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result<FileUploadResult>> Handle(UploadFileCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<FileUploadResult>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        // Validate file
        if (request.File.Length == 0)
            return Result<FileUploadResult>.Failure(Error.Validation(ErrorCodes.FileEmpty, "File cannot be empty"));

        if (request.File.Length > 52428800) // 50MB
            return Result<FileUploadResult>.Failure(Error.Validation(ErrorCodes.FileTooLarge, "File size cannot exceed 50MB"));

        // Validate file content against magic bytes to prevent Content-Type spoofing
        var signatureResult = await FileSignatureValidator.ValidateAsync(
            request.File.FileStream,
            Path.GetExtension(request.File.FileName),
            cancellationToken);

        if (signatureResult.IsFailure)
            return Result<FileUploadResult>.Failure(signatureResult.Error);

        // Generate unique file name
        var extension = Path.GetExtension(request.File.FileName);
        var uniqueFileName = $"{Guid.NewGuid()}{extension}";

        // Save file to storage
        var saveResult = await _fileStorageService.SaveFileAsync(
            request.File.FileStream,
            uniqueFileName,
            request.File.ContentType,
            cancellationToken);

        if (saveResult.IsFailure)
            return Result<FileUploadResult>.Failure(saveResult.Error);

        // Create file metadata
        var metadataResult = FileMetadataAggregate.Create(
            uniqueFileName,
            request.File.FileName,
            request.File.ContentType,
            request.File.Length,
            saveResult.Value,
            currentUserId,
            _dateTimeProvider.UtcNow,
            request.RelatedEntityType,
            request.RelatedEntityId,
            request.AccessControl);

        if (metadataResult.IsFailure)
            return Result<FileUploadResult>.Failure(metadataResult.Error);

        await _fileMetadataRepository.AddAsync(metadataResult.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var file = metadataResult.Value;
        return Result<FileUploadResult>.Success(new FileUploadResult(file.Id.Value, file.OriginalFileName, file.Size));
    }
}
