using FluentValidation;

namespace Chat.Application.Commands.MarkAsRead;

public sealed class MarkAsReadCommandValidator : AbstractValidator<MarkAsReadCommand>
{
    public MarkAsReadCommandValidator()
    {
        RuleFor(c => c.RoomId)
            .NotEmpty()
            .WithMessage("Room ID is required");

        RuleFor(c => c.LastReadMessageId)
            .NotEmpty()
            .WithMessage("Last read message ID is required");
    }
}
