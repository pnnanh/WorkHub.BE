using FluentValidation;
using SharedKernel.Validation;

namespace Meetings.Application.Commands.CreateMeeting;

public sealed class CreateMeetingCommandValidator : AbstractValidator<CreateMeetingCommand>
{
    public CreateMeetingCommandValidator()
    {
        RuleFor(x => x.Title)
            .RuleForTitle("Meeting title");

        RuleFor(x => x.Description)
            .RuleForOptionalDescription();

        RuleFor(x => x.StartTime)
            .RuleForStartTimeNotInPast("Start time is required");

        RuleFor(x => x.EndTime)
            .RuleForEndTimeAfterStart(x => x.StartTime, "End time is required");

        RuleFor(x => x.Location)
            .MaximumLength(500).WithMessage("Location cannot exceed 500 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.Location));

        RuleFor(x => x.MeetingUrl)
            .MaximumLength(500).WithMessage("Meeting URL cannot exceed 500 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.MeetingUrl));

        RuleFor(x => x.AttendeeIds)
            .Must(ids => ids == null || ids.Count <= 100)
            .WithMessage("Cannot add more than 100 attendees");
    }
}
