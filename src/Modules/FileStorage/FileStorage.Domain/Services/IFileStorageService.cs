using BuildingBlocks.Results;

namespace FileStorage.Domain.Services;

public interface IFileStorageService
{
    System.Threading.Tasks.Task<Result<string>> SaveFileAsync(
        Stream fileStream,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task<Result<Stream>> GetFileAsync(
        string storagePath,
        CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task<Result> DeleteFileAsync(
        string storagePath,
        CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task<bool> FileExistsAsync(
        string storagePath,
        CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task<Result<string>> GetTemporaryUrlAsync(
        string storagePath,
        DateTime expiresAt,
        CancellationToken cancellationToken = default);
}
