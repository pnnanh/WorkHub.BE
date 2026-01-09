using FluentValidation;

namespace Meetings.Application.Commands.EndMeeting;

public sealed class EndMeetingCommandValidator : AbstractValidator<EndMeetingCommand>
{
    public EndMeetingCommandValidator()
    {
        RuleFor(x => x.MeetingId)
            .NotEmpty().WithMessage("Meeting ID is required");
    }
}
