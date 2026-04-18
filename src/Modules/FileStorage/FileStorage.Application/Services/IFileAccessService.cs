namespace FileStorage.Application.Services;

using BuildingBlocks.Results;
using FileStorage.Domain.Aggregates;

public interface IFileAccessService
{
    Task<bool> CanUserAccessFileAsync(
        FileMetadata fileMetadata,
        Guid userId,
        CancellationToken cancellationToken);
}
