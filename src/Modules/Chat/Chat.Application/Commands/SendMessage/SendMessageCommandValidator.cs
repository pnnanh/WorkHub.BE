using FluentValidation;
using SharedKernel.Validation;

namespace Chat.Application.Commands.SendMessage;

public sealed class SendMessageCommandValidator : AbstractValidator<SendMessageCommand>
{
    public SendMessageCommandValidator()
    {
        RuleFor(x => x.RoomId)
            .RuleForGuidId("Room ID");

        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Message content is required")
            .MaximumLength(5000).WithMessage("Message cannot exceed 5000 characters");

        RuleFor(x => x.AttachmentUrls)
            .Must(urls => urls == null || urls.Count <= 10)
            .WithMessage("Cannot attach more than 10 files");
    }
}
