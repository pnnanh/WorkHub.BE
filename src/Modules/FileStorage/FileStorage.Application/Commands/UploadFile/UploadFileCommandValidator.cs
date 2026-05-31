using BuildingBlocks.Results;
using FluentValidation;

namespace FileStorage.Application.Commands.UploadFile;

/// <summary>
/// Validates uploaded file content against known magic bytes to prevent Content-Type spoofing.
/// Rejects executable and script signatures regardless of declared extension or MIME type.
/// </summary>
internal static class FileSignatureValidator
{
    private const int HeaderSize = 16;

    // Signatures that are always rejected — executables and scripts
    private static readonly byte[][] BlockedSignatures =
    [
        [0x4D, 0x5A],                                // MZ — Windows PE executable / DLL
        [0x7F, 0x45, 0x4C, 0x46],                    // ELF — Linux/Unix executable
        [0x23, 0x21],                                 // #! — shell/script shebang
        [0xCA, 0xFE, 0xBA, 0xBE],                    // Java class file
        [0x50, 0x4B, 0x03, 0x04, 0x14, 0x00, 0x06],  // OOXML strict (macros-enabled Office)
    ];

    // Expected leading bytes per extension (empty array = no strict signature required)
    private static readonly Dictionary<string, byte[][]> AllowedSignatures
        = new(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"]  = [[0xFF, 0xD8, 0xFF]],
            [".jpeg"] = [[0xFF, 0xD8, 0xFF]],
            [".png"]  = [[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]],
            [".gif"]  = [[0x47, 0x49, 0x46, 0x38]],
            [".bmp"]  = [[0x42, 0x4D]],
            [".pdf"]  = [[0x25, 0x50, 0x44, 0x46]],

            // ZIP-based (DOCX / XLSX / PPTX / ZIP all share the PK header)
            [".zip"]  = [[0x50, 0x4B, 0x03, 0x04]],
            [".docx"] = [[0x50, 0x4B, 0x03, 0x04]],
            [".xlsx"] = [[0x50, 0x4B, 0x03, 0x04]],
            [".pptx"] = [[0x50, 0x4B, 0x03, 0x04]],

            // Legacy Office — OLE Compound Document
            [".doc"]  = [[0xD0, 0xCF, 0x11, 0xE0]],
            [".xls"]  = [[0xD0, 0xCF, 0x11, 0xE0]],
            [".ppt"]  = [[0xD0, 0xCF, 0x11, 0xE0]],

            // RAR: "Rar!"
            [".rar"]  = [[0x52, 0x61, 0x72, 0x21]],

            // 7-Zip
            [".7z"]   = [[0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C]],

            // Text formats — no strict byte signature; rely on blocklist + MIME validation
            [".txt"]  = [],
            [".csv"]  = [],
        };

    public static async Task<Result> ValidateAsync(
        Stream fileStream,
        string extension,
        CancellationToken cancellationToken = default)
    {
        if (!fileStream.CanSeek)
            return Result.Success(); // Non-seekable: rely solely on MIME + extension validation

        var originalPosition = fileStream.Position;
        fileStream.Seek(0, SeekOrigin.Begin);

        var header = new byte[HeaderSize];
        var bytesRead = await fileStream.ReadAsync(header.AsMemory(0, HeaderSize), cancellationToken);
        fileStream.Seek(originalPosition, SeekOrigin.Begin);

        var actualHeader = header.AsSpan(0, bytesRead);

        // Always reject known dangerous signatures
        foreach (var blocked in BlockedSignatures)
        {
            if (StartsWith(actualHeader, blocked))
                return Result.Failure(Error.Validation(
                    ErrorCodes.FileInvalidType,
                    "The uploaded file contains a disallowed file signature."));
        }

        var ext = extension.ToLowerInvariant();
        if (!AllowedSignatures.TryGetValue(ext, out var expectedSignatures))
            return Result.Failure(Error.Validation(
                ErrorCodes.FileInvalidType,
                $"File type '{ext}' is not permitted."));

        // No strict signature required for this extension (e.g., .txt, .csv)
        if (expectedSignatures.Length == 0)
            return Result.Success();

        // Verify file content starts with one of the expected signatures
        var matchesExpected = false;
        foreach (var sig in expectedSignatures)
        {
            if (StartsWith(actualHeader, sig))
            {
                matchesExpected = true;
                break;
            }
        }
        return matchesExpected
            ? Result.Success()
            : Result.Failure(Error.Validation(
                ErrorCodes.FileInvalidType,
                "The file content does not match the declared file type."));
    }

    private static bool StartsWith(ReadOnlySpan<byte> data, byte[] signature)
    {
        if (data.Length < signature.Length)
            return false;

        return data[..signature.Length].SequenceEqual(signature);
    }
}

public sealed class UploadFileCommandValidator : AbstractValidator<UploadFileCommand>
{
    private static readonly string[] AllowedExtensions =
    [
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx",
        ".jpg", ".jpeg", ".png", ".gif", ".bmp",
        ".zip", ".rar", ".7z",
        ".txt", ".csv"
    ];

    private static readonly Dictionary<string, string[]> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        { ".pdf",  ["application/pdf"] },
        { ".doc",  ["application/msword"] },
        { ".docx", ["application/vnd.openxmlformats-officedocument.wordprocessingml.document"] },
        { ".xls",  ["application/vnd.ms-excel"] },
        { ".xlsx", ["application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"] },
        { ".ppt",  ["application/vnd.ms-powerpoint"] },
        { ".pptx", ["application/vnd.openxmlformats-officedocument.presentationml.presentation"] },
        { ".jpg",  ["image/jpeg"] },
        { ".jpeg", ["image/jpeg"] },
        { ".png",  ["image/png"] },
        { ".gif",  ["image/gif"] },
        { ".bmp",  ["image/bmp", "image/x-bmp"] },
        { ".zip",  ["application/zip", "application/x-zip-compressed"] },
        { ".rar",  ["application/x-rar-compressed", "application/vnd.rar"] },
        { ".7z",   ["application/x-7z-compressed"] },
        { ".txt",  ["text/plain"] },
        { ".csv",  ["text/csv", "text/plain", "application/csv"] },
    };

    public UploadFileCommandValidator()
    {
        RuleFor(x => x.File)
            .NotNull().WithMessage("File is required");

        RuleFor(x => x.File.Length)
            .GreaterThan(0).WithMessage("File cannot be empty")
            .LessThanOrEqualTo(52428800).WithMessage("File size cannot exceed 50MB")
            .When(x => x.File is not null);

        RuleFor(x => x.File.FileName)
            .Must(fileName =>
            {
                var extension = Path.GetExtension(fileName).ToLowerInvariant();
                return AllowedExtensions.Contains(extension);
            }).WithMessage("File type not allowed")
            .When(x => x.File is not null);

        RuleFor(x => x.File)
            .Must(file =>
            {
                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!AllowedMimeTypes.TryGetValue(extension, out var expectedMimes))
                    return false;
                var contentType = (file.ContentType ?? string.Empty).Split(';')[0].Trim();
                return expectedMimes.Contains(contentType, StringComparer.OrdinalIgnoreCase);
            }).WithMessage("File content type does not match the declared file extension")
            .When(x => x.File is not null);

        RuleFor(x => x.AccessControl)
            .IsInEnum().WithMessage("Invalid access control type");
    }
}
