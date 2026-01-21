using FluentValidation;

namespace Meetings.Application.Commands.UpdateAgendaItem;

public sealed class UpdateAgendaItemCommandValidator : AbstractValidator<UpdateAgendaItemCommand>
{
    public UpdateAgendaItemCommandValidator()
    {
        RuleFor(c => c.MeetingId)
            .NotEmpty()
            .WithMessage("Meeting ID is required");

        RuleFor(c => c.AgendaItemId)
            .NotEmpty()
            .WithMessage("Agenda item ID is required");

        RuleFor(c => c.Title)
            .NotEmpty()
            .WithMessage("Title is required")
            .MaximumLength(200)
            .WithMessage("Title cannot exceed 200 characters");

        RuleFor(c => c.DurationMinutes)
            .GreaterThan(0)
            .WithMessage("Duration must be positive");

        RuleFor(c => c.Description)
            .MaximumLength(1000)
            .WithMessage("Description cannot exceed 1000 characters")
            .When(c => !string.IsNullOrEmpty(c.Description));
    }
}
