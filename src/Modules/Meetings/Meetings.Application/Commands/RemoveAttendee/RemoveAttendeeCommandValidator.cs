using FluentValidation;

namespace Meetings.Application.Commands.RemoveAttendee;

public sealed class RemoveAttendeeCommandValidator : AbstractValidator<RemoveAttendeeCommand>
{
    public RemoveAttendeeCommandValidator()
    {
        RuleFor(x => x.MeetingId)
            .NotEmpty()
            .WithMessage("Meeting ID is required");

        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required");
    }
}
