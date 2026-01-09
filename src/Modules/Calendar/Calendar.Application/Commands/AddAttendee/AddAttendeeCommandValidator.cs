using FluentValidation;

namespace Calendar.Application.Commands.AddAttendee;

public sealed class AddAttendeeCommandValidator : AbstractValidator<AddAttendeeCommand>
{
    public AddAttendeeCommandValidator()
    {
        RuleFor(x => x.EventId)
            .NotEmpty().WithMessage("Event ID is required");

        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required");
    }
}
