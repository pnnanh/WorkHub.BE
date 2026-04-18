using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using FileStorage.Domain.Repositories;
using Microsoft.Extensions.Logging;
using SharedKernel.Domain.Enums;

namespace FileStorage.Application.Events;

public sealed class OrganizationArchivedRestrictFilesHandler
    : IdempotentDomainEventHandler<OrganizationArchivedIntegrationEvent>
{
    private readonly IFileMetadataRepository _fileMetadataRepository;
    private readonly IFileStorageUnitOfWork _unitOfWork;

    public OrganizationArchivedRestrictFilesHandler(
        IFileMetadataRepository fileMetadataRepository,
        IFileStorageUnitOfWork unitOfWork,
        IIdempotencyStore idempotency,
        ILogger<OrganizationArchivedRestrictFilesHandler> logger)
        : base(idempotency, logger)
    {
        _fileMetadataRepository = fileMetadataRepository;
        _unitOfWork = unitOfWork;
    }

    protected override async Task<string> HandleCoreAsync(
        OrganizationArchivedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        var files = await _fileMetadataRepository.GetByRelatedEntityAsync(
            "Organization",
            notification.OrganizationId,
            cancellationToken);

        var restrictedCount = 0;
        foreach (var file in files)
        {
            if (file.AccessControl == FileAccessControl.Restricted)
            {
                continue;
            }

            var result = file.UpdateAccessControl(FileAccessControl.Restricted);
            if (result.IsSuccess)
            {
                restrictedCount++;
            }
        }

        if (restrictedCount > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        Logger.LogInformation(
            "Restricted {FileCount} files for archived organization {OrganizationId}",
            restrictedCount,
            notification.OrganizationId);

        return $"OrganizationId: {notification.OrganizationId}, FilesRestricted: {restrictedCount}";
    }
}
