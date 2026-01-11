using FileStorage.Application.Commands;
using FluentValidation;

namespace FileStorage.Application.Validators;

public sealed class DeleteFileCommandValidator : AbstractValidator<DeleteFileCommand>
{
    public DeleteFileCommandValidator()
    {
        RuleFor(x => x.FileId)
            .NotEmpty().WithMessage("File ID is required");
    }
}
