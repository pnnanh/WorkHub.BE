using FluentValidation;

namespace Meetings.Application.Commands.AddAttendee;

public sealed class AddAttendeeCommandValidator : AbstractValidator<AddAttendeeCommand>
{
    public AddAttendeeCommandValidator()
    {
        RuleFor(x => x.MeetingId)
            .NotEmpty().WithMessage("Meeting ID is required");

        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required");
    }
}
