using FluentValidation;
using SharedKernel.Validation;

namespace Meetings.Application.Commands.AddMinutes;

public sealed class AddMinutesCommandValidator : AbstractValidator<AddMinutesCommand>
{
    public AddMinutesCommandValidator()
    {
        RuleFor(x => x.MeetingId)
            .RuleForGuidId("Meeting ID");

        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Minutes content is required")
            .MaximumLength(10000).WithMessage("Minutes content cannot exceed 10,000 characters");

        RuleFor(x => x.ActionItems)
            .Must(items => items == null || items.Count <= 50)
            .WithMessage("Cannot have more than 50 action items");

        RuleForEach(x => x.ActionItems)
            .ChildRules(actionItem =>
            {
                actionItem.RuleFor(a => a.Description)
                    .NotEmpty().WithMessage("Action item description is required")
                    .MaximumLength(500).WithMessage("Action item description cannot exceed 500 characters");

                actionItem.RuleFor(a => a.DueDate)
                    .GreaterThanOrEqualTo(DateTime.UtcNow.Date)
                    .WithMessage("Due date cannot be in the past")
                    .When(a => a.DueDate.HasValue);
            })
            .When(x => x.ActionItems != null);
    }
}
