using BuildingBlocks.Results;
using FileStorage.Domain.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace FileStorage.Infrastructure.Services;

public sealed class LocalFileStorageService : IFileStorageService
{
    private readonly string _uploadPath;
    private readonly ILogger<LocalFileStorageService> _logger;
    private readonly string _urlSigningKey;

    public LocalFileStorageService(IConfiguration configuration, ILogger<LocalFileStorageService> logger)
    {
        _uploadPath = configuration["FileStorage:LocalPath"] ?? "uploads";
        _logger = logger;
        _urlSigningKey = configuration["FileStorage:UrlSigningKey"]
            ?? throw new InvalidOperationException(
                "FileStorage:UrlSigningKey is required. Set it via configuration or environment variable FileStorage__UrlSigningKey.");

        if (_urlSigningKey.Length < 32)
            throw new InvalidOperationException(
                "FileStorage:UrlSigningKey must be at least 32 characters for HMAC-SHA256 security.");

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
            var uploadRoot = Path.GetFullPath(_uploadPath);
            var fullPath = Path.GetFullPath(Path.Combine(_uploadPath, storagePath));

            // Prevent path traversal attacks
            if (!fullPath.StartsWith(uploadRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
                !fullPath.Equals(uploadRoot, StringComparison.OrdinalIgnoreCase))
            {
                return Result<Stream>.Failure(
                    Error.Validation(ErrorCodes.FileStorageFileNotFound, "Invalid file path"));
            }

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
            var uploadRoot = Path.GetFullPath(_uploadPath);
            var fullPath = Path.GetFullPath(Path.Combine(_uploadPath, storagePath));

            // Prevent path traversal attacks
            if (!fullPath.StartsWith(uploadRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
                !fullPath.Equals(uploadRoot, StringComparison.OrdinalIgnoreCase))
            {
                return System.Threading.Tasks.Task.FromResult(Result.Success());
            }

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
            try
            {
                // Create HMAC signature to validate URL hasn't been tampered
                var payload = $"{storagePath}|{expiresAt:O}";
                var signature = ComputeHmacSha256(payload, _urlSigningKey);
                var encodedSig = WebEncoders.Base64UrlEncode(Convert.FromBase64String(signature));

                // Build signed download URL
                var expiresStr = expiresAt.ToString("O");
                var downloadUrl = $"/api/v1/files/{storagePath}/download" +
                    $"?expires={WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(expiresStr))}" +
                    $"&sig={encodedSig}";

                return System.Threading.Tasks.Task.FromResult(Result<string>.Success(downloadUrl));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate temporary URL for {StoragePath}", storagePath);
                return System.Threading.Tasks.Task.FromResult(
                    Result<string>.Failure(Error.Internal(ErrorCodes.FileStorageUrlGenerationFailed, "Failed to generate URL")));
            }
        }

        private static string ComputeHmacSha256(string data, string key)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(key));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
            return Convert.ToBase64String(hash);
        }
    }
