using FluentValidation;

namespace Calendar.Application.Commands.RemoveAttendee;

public sealed class RemoveAttendeeCommandValidator : AbstractValidator<RemoveAttendeeCommand>
{
    public RemoveAttendeeCommandValidator()
    {
        RuleFor(x => x.EventId)
            .NotEmpty().WithMessage("Event ID is required");

        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required");
    }
}
