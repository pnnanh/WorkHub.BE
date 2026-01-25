using FluentValidation;

namespace FileStorage.Application.Commands.UpdateFileMetadata;

public sealed class UpdateFileMetadataCommandValidator : AbstractValidator<UpdateFileMetadataCommand>
{
    public UpdateFileMetadataCommandValidator()
    {
        RuleFor(x => x.FileId)
            .NotEmpty()
            .WithMessage("File ID is required");

        RuleFor(x => x.NewFileName)
            .MaximumLength(255)
            .When(x => x.NewFileName is not null)
            .WithMessage("File name cannot exceed 255 characters");
    }
}
