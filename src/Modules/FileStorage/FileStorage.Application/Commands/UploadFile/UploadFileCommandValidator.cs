using FluentValidation;

namespace FileStorage.Application.Commands.UploadFile;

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
