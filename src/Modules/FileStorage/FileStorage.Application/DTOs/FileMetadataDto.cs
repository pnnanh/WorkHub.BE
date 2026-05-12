using SharedKernel.Domain.Enums;

namespace FileStorage.Application.DTOs;

public sealed record FileMetadataDto(
    Guid Id,
    string FileName,
    string OriginalFileName,
    string MimeType,
    long FileSize,
    Guid UploadedBy,
    DateTime UploadedAt,
    string? EntityType,
    Guid? EntityId,
    FileAccessControl Visibility,
    int FileType);
