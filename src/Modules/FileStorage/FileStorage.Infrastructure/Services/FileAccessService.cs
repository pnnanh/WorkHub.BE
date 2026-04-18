namespace FileStorage.Infrastructure.Services;

using FileStorage.Application.Services;
using FileStorage.Domain.Aggregates;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;

public sealed class FileAccessService : IFileAccessService
{
    private readonly IEntityAccessChecker _entityAccessChecker;

    public FileAccessService(IEntityAccessChecker entityAccessChecker)
    {
        _entityAccessChecker = entityAccessChecker;
    }

    public async Task<bool> CanUserAccessFileAsync(
        FileMetadata fileMetadata, Guid userId, CancellationToken cancellationToken)
    {
        // 1. Owner always has access
        if (fileMetadata.UploadedBy == userId)
            return true;

        // 2. Deleted files → deny
        if (fileMetadata.IsDeleted)
            return false;

        // 3. Access control check
        return fileMetadata.AccessControl switch
        {
            FileAccessControl.Public => true, // Any authenticated user

            FileAccessControl.Private => false, // Owner only (already checked)

            FileAccessControl.Restricted => await CheckEntityAccessAsync(
                fileMetadata, userId, cancellationToken),

            _ => false // Fail closed
        };
    }

    private async Task<bool> CheckEntityAccessAsync(
        FileMetadata fileMetadata, Guid userId, CancellationToken cancellationToken)
    {
        // No related entity → owner-only fallback
        if (fileMetadata.RelatedEntityId is null || fileMetadata.RelatedEntityType is null)
            return false;

        return await _entityAccessChecker.CanAccessEntityAsync(
            userId,
            fileMetadata.RelatedEntityType,
            fileMetadata.RelatedEntityId.Value,
            cancellationToken);
    }
}
