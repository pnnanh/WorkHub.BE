using FluentValidation;

namespace Meetings.Application.Commands.StartMeeting;

public sealed class StartMeetingCommandValidator : AbstractValidator<StartMeetingCommand>
{
    public StartMeetingCommandValidator()
    {
        RuleFor(x => x.MeetingId)
            .NotEmpty().WithMessage("Meeting ID is required");
    }
}
