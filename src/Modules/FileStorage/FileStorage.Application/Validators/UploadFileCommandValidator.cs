using FileStorage.Application.Commands;
using FluentValidation;

namespace FileStorage.Application.Validators;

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
            .NotNull().WithMessage("File is required")
            .Must(file => file.Length > 0).WithMessage("File cannot be empty")
            .Must(file => file.Length <= 52428800).WithMessage("File size cannot exceed 50MB")
            .Must(file =>
            {
                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                return AllowedExtensions.Contains(extension);
            }).WithMessage("File type not allowed");

        RuleFor(x => x.AccessControl)
            .IsInEnum().WithMessage("Invalid access control type");
    }
}
