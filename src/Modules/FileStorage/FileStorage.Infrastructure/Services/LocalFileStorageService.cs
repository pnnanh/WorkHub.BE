using BuildingBlocks.Results;
using FileStorage.Domain.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FileStorage.Infrastructure.Services;

public sealed class LocalFileStorageService : IFileStorageService
{
    private readonly string _uploadPath;
    private readonly ILogger<LocalFileStorageService> _logger;

    public LocalFileStorageService(IConfiguration configuration, ILogger<LocalFileStorageService> logger)
    {
        _uploadPath = configuration["FileStorage:LocalPath"] ?? "uploads";
        _logger = logger;
        
        // Ensure upload directory exists
        if (!Directory.Exists(_uploadPath))
        {
            Directory.CreateDirectory(_uploadPath);
        }
    }

    public async System.Threading.Tasks.Task<Result<string>> SaveFileAsync(
        Stream fileStream,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Create year/month subdirectories
            var now = DateTime.UtcNow;
            var yearMonth = Path.Combine(_uploadPath, now.Year.ToString(), now.Month.ToString("D2"));
            
            if (!Directory.Exists(yearMonth))
            {
                Directory.CreateDirectory(yearMonth);
            }

            // Full file path
            var filePath = Path.Combine(yearMonth, fileName);

            // Save file
            using var fileStreamOutput = new FileStream(filePath, FileMode.Create, FileAccess.Write);
            await fileStream.CopyToAsync(fileStreamOutput, cancellationToken);

            // Return relative path
            var relativePath = Path.Combine(now.Year.ToString(), now.Month.ToString("D2"), fileName);
            return Result<string>.Success(relativePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save file {FileName}", fileName);
            return Result<string>.Failure(
                Error.Internal(ErrorCodes.FileStorageSaveFailed, "Failed to save file"));
        }
    }

    public async System.Threading.Tasks.Task<Result<Stream>> GetFileAsync(
        string storagePath,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var fullPath = Path.Combine(_uploadPath, storagePath);

            if (!File.Exists(fullPath))
            {
                return Result<Stream>.Failure(
                    Error.NotFound(ErrorCodes.FileStorageFileNotFound, "Physical file not found"));
            }

            var memoryStream = new MemoryStream();
            using var fileStream = new FileStream(fullPath, FileMode.Open, FileAccess.Read);
            await fileStream.CopyToAsync(memoryStream, cancellationToken);
            memoryStream.Position = 0;

            return Result<Stream>.Success(memoryStream);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to read file {StoragePath}", storagePath);
            return Result<Stream>.Failure(
                Error.Internal(ErrorCodes.FileStorageReadFailed, "Failed to read file"));
        }
    }

    public System.Threading.Tasks.Task<Result> DeleteFileAsync(
        string storagePath,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var fullPath = Path.Combine(_uploadPath, storagePath);

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }

            return System.Threading.Tasks.Task.FromResult(Result.Success());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete file {StoragePath}", storagePath);
            return System.Threading.Tasks.Task.FromResult(
                Result.Failure(Error.Internal(ErrorCodes.FileStorageDeleteFailed, "Failed to delete file")));
        }
    }

    public System.Threading.Tasks.Task<bool> FileExistsAsync(
            string storagePath,
            CancellationToken cancellationToken = default)
        {
            var fullPath = Path.Combine(_uploadPath, storagePath);
            return System.Threading.Tasks.Task.FromResult(File.Exists(fullPath));
        }

        public System.Threading.Tasks.Task<Result<string>> GetTemporaryUrlAsync(
            string storagePath,
            DateTime expiresAt,
            CancellationToken cancellationToken = default)
        {
            // For local file storage, we generate a simple URL pointing to the download endpoint
            // In production with cloud storage (S3/Azure Blob), this would generate a pre-signed URL
            var downloadUrl = $"/api/v1/files/{storagePath}/download?expires={expiresAt:O}";
            return System.Threading.Tasks.Task.FromResult(Result<string>.Success(downloadUrl));
        }
    }
