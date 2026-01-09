using FluentValidation;

namespace Chat.Application.Commands.ReactToMessage;

public sealed class ReactToMessageCommandValidator : AbstractValidator<ReactToMessageCommand>
{
    public ReactToMessageCommandValidator()
    {
        RuleFor(x => x.MessageId)
            .NotEmpty().WithMessage("Message ID is required");

        RuleFor(x => x.Reaction)
            .IsInEnum().WithMessage("Invalid reaction type");
    }
}
