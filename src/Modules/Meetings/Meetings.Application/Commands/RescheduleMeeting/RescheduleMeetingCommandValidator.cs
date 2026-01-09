using FluentValidation;

namespace Meetings.Application.Commands.RescheduleMeeting;

public sealed class RescheduleMeetingCommandValidator : AbstractValidator<RescheduleMeetingCommand>
{
    public RescheduleMeetingCommandValidator()
    {
        RuleFor(x => x.MeetingId)
            .NotEmpty().WithMessage("Meeting ID is required");

        RuleFor(x => x.NewStartTime)
            .NotEmpty().WithMessage("New start time is required")
            .GreaterThanOrEqualTo(DateTime.UtcNow).WithMessage("Start time cannot be in the past");

        RuleFor(x => x.NewEndTime)
            .NotEmpty().WithMessage("New end time is required")
            .GreaterThan(x => x.NewStartTime).WithMessage("End time must be after start time");
    }
}
