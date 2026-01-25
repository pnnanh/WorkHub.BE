using BuildingBlocks.Domain;
using BuildingBlocks.Result;
using FileStorage.Domain.Events;
using SharedKernel.Domain.Enums;

namespace FileStorage.Domain.Aggregates;

public sealed class FileMetadata : AggregateRoot<FileMetadataId>
{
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

    private FileMetadata() { } // EF Core

    private FileMetadata(
        FileMetadataId id,
        string fileName,
        string originalFileName,
        string contentType,
        long size,
        string storagePath,
        Guid uploadedBy,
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
        UploadedAt = DateTime.UtcNow;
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
        string? relatedEntityType = null,
        Guid? relatedEntityId = null,
        FileAccessControl accessControl = FileAccessControl.Private)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return Result<FileMetadata>.Failure(
                Error.Validation("FileMetadata.FileNameRequired", "File name is required"));

        if (string.IsNullOrWhiteSpace(originalFileName))
            return Result<FileMetadata>.Failure(
                Error.Validation("FileMetadata.OriginalFileNameRequired", "Original file name is required"));

        if (string.IsNullOrWhiteSpace(contentType))
            return Result<FileMetadata>.Failure(
                Error.Validation("FileMetadata.ContentTypeRequired", "Content type is required"));

        if (size <= 0)
            return Result<FileMetadata>.Failure(
                Error.Validation("FileMetadata.InvalidSize", "File size must be greater than 0"));

        if (size > 52428800) // 50MB
            return Result<FileMetadata>.Failure(
                Error.Validation("FileMetadata.FileTooLarge", "File size cannot exceed 50MB"));

        if (string.IsNullOrWhiteSpace(storagePath))
            return Result<FileMetadata>.Failure(
                Error.Validation("FileMetadata.StoragePathRequired", "Storage path is required"));

        if (uploadedBy == Guid.Empty)
            return Result<FileMetadata>.Failure(
                Error.Validation("FileMetadata.InvalidUploadedBy", "UploadedBy is required"));

        var id = FileMetadataId.New();
        var fileMetadata = new FileMetadata(
            id,
            fileName,
            originalFileName,
            contentType,
            size,
            storagePath,
            uploadedBy,
            relatedEntityType,
            relatedEntityId,
            accessControl);

        fileMetadata.RaiseDomainEvent(new FileUploadedDomainEvent(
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
                        Error.Validation("FileMetadata.FileNameRequired", "File name is required"));

                if (newFileName.Length > 255)
                    return Result.Failure(
                        Error.Validation("FileMetadata.FileNameTooLong", "File name cannot exceed 255 characters"));

                OriginalFileName = newFileName;

                return Result.Success();
            }
        }
