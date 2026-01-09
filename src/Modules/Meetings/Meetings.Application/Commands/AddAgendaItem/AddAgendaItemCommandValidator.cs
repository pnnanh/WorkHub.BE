using FluentValidation;

namespace Meetings.Application.Commands.AddAgendaItem;

public sealed class AddAgendaItemCommandValidator : AbstractValidator<AddAgendaItemCommand>
{
    public AddAgendaItemCommandValidator()
    {
        RuleFor(x => x.MeetingId)
            .NotEmpty().WithMessage("Meeting ID is required");

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Agenda item title is required")
            .MaximumLength(200).WithMessage("Title cannot exceed 200 characters");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description cannot exceed 1000 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.Description));

        RuleFor(x => x.DurationMinutes)
            .GreaterThan(0).WithMessage("Duration must be greater than 0")
            .LessThanOrEqualTo(480).WithMessage("Duration cannot exceed 8 hours");
    }
}
