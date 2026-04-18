using FluentValidation;
using SharedKernel.Validation;

namespace Calendar.Application.Commands.CreateEvent;

public sealed class CreateEventCommandValidator : AbstractValidator<CreateEventCommand>
{
    public CreateEventCommandValidator()
    {
        RuleFor(x => x.Title)
            .RuleForTitle("Event title");

        RuleFor(x => x.Description)
            .RuleForOptionalDescription();

        RuleFor(x => x.StartTime)
            .RuleForStartTimeNotInPast("Start time is required");

        RuleFor(x => x.EndTime)
            .RuleForEndTimeAfterStart(x => x.StartTime, "End time is required");

        RuleFor(x => x.EventType)
            .IsInEnum().WithMessage("Invalid event type");

        RuleFor(x => x.Location)
            .MaximumLength(500).WithMessage("Location cannot exceed 500 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.Location));

        RuleFor(x => x.AttendeeIds)
            .Must(ids => ids == null || ids.Count <= 100)
            .WithMessage("Cannot have more than 100 attendees per event")
            .When(x => x.AttendeeIds != null);
    }
}
