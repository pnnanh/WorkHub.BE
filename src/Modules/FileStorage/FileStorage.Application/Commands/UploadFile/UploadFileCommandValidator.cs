using FluentValidation;

namespace FileStorage.Application.Commands.UploadFile;

public sealed class UploadFileCommandValidator : AbstractValidator<UploadFileCommand>
{
    private static readonly string[] AllowedExtensions = new[]
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx",
        ".jpg", ".jpeg", ".png", ".gif", ".bmp",
        ".zip", ".rar", ".7z",
        ".txt", ".csv"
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

        RuleFor(x => x.AccessControl)
            .IsInEnum().WithMessage("Invalid access control type");
    }
}
