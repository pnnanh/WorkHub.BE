using FluentValidation;

namespace Meetings.Application.Commands.DeleteAgendaItem;

public sealed class DeleteAgendaItemCommandValidator : AbstractValidator<DeleteAgendaItemCommand>
{
    public DeleteAgendaItemCommandValidator()
    {
        RuleFor(c => c.MeetingId)
            .NotEmpty()
            .WithMessage("Meeting ID is required");

        RuleFor(c => c.AgendaItemId)
            .NotEmpty()
            .WithMessage("Agenda item ID is required");
    }
}
