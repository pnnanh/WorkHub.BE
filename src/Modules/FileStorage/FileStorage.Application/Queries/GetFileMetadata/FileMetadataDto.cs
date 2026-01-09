using SharedKernel.Domain.Enums;

namespace FileStorage.Application.Queries.GetFileMetadata;

public sealed record FileMetadataDto(
    Guid Id,
    string FileName,
    string OriginalFileName,
    string ContentType,
    long Size,
    Guid UploadedBy,
    DateTime UploadedAt,
    string? RelatedEntityType,
    Guid? RelatedEntityId,
    FileAccessControl AccessControl);
