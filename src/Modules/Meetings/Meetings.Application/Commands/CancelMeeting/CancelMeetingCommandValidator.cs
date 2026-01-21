using FluentValidation;

namespace Meetings.Application.Commands.CancelMeeting;

public sealed class CancelMeetingCommandValidator : AbstractValidator<CancelMeetingCommand>
{
    public CancelMeetingCommandValidator()
    {
        RuleFor(c => c.MeetingId)
            .NotEmpty()
            .WithMessage("Meeting ID is required");

        RuleFor(c => c.CancellationReason)
            .MaximumLength(500)
            .WithMessage("Cancellation reason cannot exceed 500 characters")
            .When(c => !string.IsNullOrWhiteSpace(c.CancellationReason));
    }
}
