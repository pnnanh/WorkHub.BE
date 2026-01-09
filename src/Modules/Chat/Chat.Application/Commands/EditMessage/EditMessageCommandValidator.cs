using FluentValidation;

namespace Chat.Application.Commands.EditMessage;

public sealed class EditMessageCommandValidator : AbstractValidator<EditMessageCommand>
{
    public EditMessageCommandValidator()
    {
        RuleFor(x => x.MessageId)
            .NotEmpty().WithMessage("Message ID is required");

        RuleFor(x => x.NewContent)
            .NotEmpty().WithMessage("Message content is required")
            .MaximumLength(5000).WithMessage("Message cannot exceed 5000 characters");
    }
}
