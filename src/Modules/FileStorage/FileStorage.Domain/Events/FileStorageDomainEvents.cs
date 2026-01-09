using BuildingBlocks.Domain;

namespace FileStorage.Domain.Events;

public sealed record FileUploadedDomainEvent(
    Guid FileMetadataId,
    string OriginalFileName,
    string ContentType,
    long Size,
    Guid UploadedBy) : DomainEvent;

public sealed record FileDeletedDomainEvent(
    Guid FileMetadataId,
    string FileName,
    Guid DeletedBy) : DomainEvent;

public sealed record FileAccessControlUpdatedDomainEvent(
    Guid FileMetadataId,
    string NewAccessControl) : DomainEvent;
