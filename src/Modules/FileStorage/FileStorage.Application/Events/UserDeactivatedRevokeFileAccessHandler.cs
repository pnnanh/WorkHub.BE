using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using FileStorage.Domain.Repositories;
using Microsoft.Extensions.Logging;
using SharedKernel.Domain.Enums;

namespace FileStorage.Application.Events;

public sealed class UserDeactivatedRevokeFileAccessHandler
    : IdempotentDomainEventHandler<UserDeactivatedIntegrationEvent>
{
    private readonly IFileMetadataRepository _fileMetadataRepository;
    private readonly IFileStorageUnitOfWork _unitOfWork;

    public UserDeactivatedRevokeFileAccessHandler(
        IFileMetadataRepository fileMetadataRepository,
        IFileStorageUnitOfWork unitOfWork,
        IIdempotencyStore idempotency,
        ILogger<UserDeactivatedRevokeFileAccessHandler> logger)
        : base(idempotency, logger)
    {
        _fileMetadataRepository = fileMetadataRepository;
        _unitOfWork = unitOfWork;
    }

    protected override async Task<string> HandleCoreAsync(
        UserDeactivatedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        const int pageSize = 200;
        var pageNumber = 1;
        var restrictedCount = 0;

        while (true)
        {
            var files = await _fileMetadataRepository.GetByUserIdAsync(
                notification.UserId,
                pageSize,
                pageNumber,
                cancellationToken);

            if (files.Count == 0)
            {
                break;
            }

            foreach (var file in files)
            {
                if (file.AccessControl != FileAccessControl.Private)
                {
                    continue;
                }

                var result = file.UpdateAccessControl(FileAccessControl.Restricted);
                if (result.IsSuccess)
                {
                    restrictedCount++;
                }
            }

            if (files.Count < pageSize)
            {
                break;
            }

            pageNumber++;
        }

        if (restrictedCount > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        Logger.LogInformation(
            "Restricted {FileCount} private files for deactivated user {UserId}",
            restrictedCount,
            notification.UserId);

        return $"UserId: {notification.UserId}, FilesRestricted: {restrictedCount}";
    }
}
