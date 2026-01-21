using FluentValidation;
using SharedKernel.Domain.Enums;

namespace Calendar.Application.Commands.RespondToEvent;

public sealed class RespondToEventCommandValidator : AbstractValidator<RespondToEventCommand>
{
    public RespondToEventCommandValidator()
    {
        RuleFor(c => c.CalendarEventId)
            .NotEmpty()
            .WithMessage("Calendar event ID is required");

        RuleFor(c => c.Response)
            .IsInEnum()
            .WithMessage("Response must be a valid attendee response status");
    }
}
