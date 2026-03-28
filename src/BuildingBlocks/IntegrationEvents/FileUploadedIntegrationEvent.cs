using BuildingBlocks.Domain;

namespace BuildingBlocks.IntegrationEvents;

public sealed record FileUploadedIntegrationEvent(
    Guid FileMetadataId,
    string OriginalFileName,
    string ContentType,
    long Size,
    Guid UploadedBy) : DomainEvent;
