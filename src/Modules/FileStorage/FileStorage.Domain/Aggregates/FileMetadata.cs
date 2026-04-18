using BuildingBlocks.Domain;
using BuildingBlocks.IntegrationEvents;
using BuildingBlocks.Results;
using FileStorage.Domain.Events;
using SharedKernel.Domain.Enums;

namespace FileStorage.Domain.Aggregates;

public sealed class FileMetadata : AggregateRoot<FileMetadataId>
{
    private const long MaxFileSizeBytes = 52_428_800; // 50MB

    public string FileName { get; private set; } = null!;
    public string OriginalFileName { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;
    public long Size { get; private set; }
    public string StoragePath { get; private set; } = null!;
    public Guid UploadedBy { get; private set; }
    public DateTime UploadedAt { get; private set; }
    public string? RelatedEntityType { get; private set; }
    public Guid? RelatedEntityId { get; private set; }
    public FileAccessControl AccessControl { get; private set; }
    public Guid? DeletedBy { get; private set; }

    private FileMetadata() { } // EF Core

    private FileMetadata(
        FileMetadataId id,
        string fileName,
        string originalFileName,
        string contentType,
        long size,
        string storagePath,
        Guid uploadedBy,
        DateTime utcNow,
        string? relatedEntityType,
        Guid? relatedEntityId,
        FileAccessControl accessControl) : base(id)
    {
        FileName = fileName;
        OriginalFileName = originalFileName;
        ContentType = contentType;
        Size = size;
        StoragePath = storagePath;
        UploadedBy = uploadedBy;
        UploadedAt = utcNow;
        RelatedEntityType = relatedEntityType;
        RelatedEntityId = relatedEntityId;
        AccessControl = accessControl;
    }

    public static Result<FileMetadata> Create(
        string fileName,
        string originalFileName,
        string contentType,
        long size,
        string storagePath,
        Guid uploadedBy,
        DateTime utcNow,
        string? relatedEntityType = null,
        Guid? relatedEntityId = null,
        FileAccessControl accessControl = FileAccessControl.Private)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return Result<FileMetadata>.Failure(
                Error.Validation(ErrorCodes.FileMetadataFileNameRequired, "File name is required"));

        if (string.IsNullOrWhiteSpace(originalFileName))
            return Result<FileMetadata>.Failure(
                Error.Validation(ErrorCodes.FileMetadataOriginalFileNameRequired, "Original file name is required"));

        if (string.IsNullOrWhiteSpace(contentType))
            return Result<FileMetadata>.Failure(
                Error.Validation(ErrorCodes.FileMetadataContentTypeRequired, "Content type is required"));

        if (size <= 0)
            return Result<FileMetadata>.Failure(
                Error.Validation(ErrorCodes.FileMetadataInvalidSize, "File size must be greater than 0"));

        if (size > MaxFileSizeBytes)
            return Result<FileMetadata>.Failure(
                Error.Validation(ErrorCodes.FileMetadataFileTooLarge, "File size cannot exceed 50MB"));

        if (string.IsNullOrWhiteSpace(storagePath))
            return Result<FileMetadata>.Failure(
                Error.Validation(ErrorCodes.FileMetadataStoragePathRequired, "Storage path is required"));

        if (uploadedBy == Guid.Empty)
            return Result<FileMetadata>.Failure(
                Error.Validation(ErrorCodes.FileMetadataInvalidUploadedBy, "UploadedBy is required"));

        var id = FileMetadataId.New();
        var fileMetadata = new FileMetadata(
            id,
            fileName,
            originalFileName,
            contentType,
            size,
            storagePath,
            uploadedBy,
            utcNow,
            relatedEntityType,
            relatedEntityId,
            accessControl);

        fileMetadata.RaiseDomainEvent(new FileUploadedIntegrationEvent(
            id.Value,
            originalFileName,
            contentType,
            size,
            uploadedBy));

        return Result<FileMetadata>.Success(fileMetadata);
    }

    public Result UpdateAccessControl(FileAccessControl newAccessControl)
    {
        if (AccessControl == newAccessControl)
            return Result.Success();

        AccessControl = newAccessControl;

        return Result.Success();
    }

    public bool CanAccessBy(Guid userId)
    {
        if (AccessControl == FileAccessControl.Public)
            return true;

        if (UploadedBy == userId)
            return true;

        // For Restricted, additional logic would check permissions table
        return false;
    }

    public Result UpdateFileName(string? newFileName)
    {
        if (string.IsNullOrWhiteSpace(newFileName))
            return Result.Failure(
                Error.Validation(ErrorCodes.FileMetadataFileNameRequired, "File name is required"));

        if (newFileName.Length > 255)
            return Result.Failure(
                Error.Validation(ErrorCodes.FileMetadataFileNameTooLong, "File name cannot exceed 255 characters"));

        OriginalFileName = newFileName;

        return Result.Success();
    }

    public Result SoftDelete(Guid deletedBy, DateTime utcNow)
    {
        if (IsDeleted)
            return Result.Success(); // Idempotent

        if (UploadedBy != deletedBy)
            return Result.Failure(Error.Forbidden(
                ErrorCodes.FileNotOwner, "Only the owner can delete this file"));

        IsDeleted = true;
        DeletedAt = utcNow;
        DeletedBy = deletedBy;

        RaiseDomainEvent(new FileDeletedIntegrationEvent(Id.Value, UploadedBy, utcNow));
        return Result.Success();
    }

    public Result Restore(Guid restoredBy, DateTime utcNow)
    {
        if (!IsDeleted)
            return Result.Failure(Error.Validation(
                ErrorCodes.FileNotDeleted, "File is not deleted"));

        // 7-day retention window
        if (DeletedAt.HasValue && (utcNow - DeletedAt.Value).TotalDays > 7)
            return Result.Failure(Error.Validation(
                ErrorCodes.FileRestoreExpired, "Restore window (7 days) has expired"));

        IsDeleted = false;
        DeletedAt = null;
        DeletedBy = null;
        return Result.Success();
    }
}