using FluentValidation;

namespace Meetings.Application.Commands.UpdateMinutes;

public sealed class UpdateMinutesCommandValidator : AbstractValidator<UpdateMinutesCommand>
{
    public UpdateMinutesCommandValidator()
    {
        RuleFor(x => x.MeetingId)
            .NotEmpty()
            .WithMessage("Meeting ID is required");

        RuleFor(x => x.Content)
            .NotEmpty()
            .WithMessage("Minutes content is required")
            .MaximumLength(10000)
            .WithMessage("Minutes content cannot exceed 10000 characters");
    }
}
