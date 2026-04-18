using FluentValidation;

namespace Calendar.Application.Queries.SuggestMeetingTimes;

public sealed class SuggestMeetingTimesQueryValidator : AbstractValidator<SuggestMeetingTimesQuery>
{
    public SuggestMeetingTimesQueryValidator()
    {
        RuleFor(x => x.AttendeeIds)
            .NotEmpty().WithMessage("At least one attendee is required")
            .Must(ids => ids.Count <= 100)
            .WithMessage("Cannot suggest times for more than 100 attendees");

        RuleFor(x => x.DurationMinutes)
            .GreaterThan(0).WithMessage("Duration must be greater than 0")
            .LessThanOrEqualTo(480).WithMessage("Duration cannot exceed 8 hours");
    }
}
