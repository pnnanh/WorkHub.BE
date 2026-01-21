using FluentValidation;
using SharedKernel.Domain.Enums;

namespace Meetings.Application.Commands.RespondToMeeting;

public sealed class RespondToMeetingCommandValidator : AbstractValidator<RespondToMeetingCommand>
{
    public RespondToMeetingCommandValidator()
    {
        RuleFor(c => c.MeetingId)
            .NotEmpty()
            .WithMessage("Meeting ID is required");

        RuleFor(c => c.Response)
            .IsInEnum()
            .WithMessage("Response must be a valid attendee response status");
    }
}
