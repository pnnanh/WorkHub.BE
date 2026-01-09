using FluentValidation;

namespace Calendar.Application.Commands.MarkLeave;

public sealed class MarkLeaveCommandValidator : AbstractValidator<MarkLeaveCommand>
{
    public MarkLeaveCommandValidator()
    {
        RuleFor(x => x.StartDate)
            .NotEmpty().WithMessage("Start date is required")
            .GreaterThanOrEqualTo(DateTime.UtcNow.Date).WithMessage("Start date cannot be in the past");

        RuleFor(x => x.EndDate)
            .NotEmpty().WithMessage("End date is required")
            .GreaterThanOrEqualTo(x => x.StartDate).WithMessage("End date must be on or after start date");

        RuleFor(x => x.LeaveType)
            .IsInEnum().WithMessage("Invalid leave type");
    }
}
