using FluentValidation;
using SharedKernel.Validation;

namespace Auth.Application.Commands.ChangePassword;

public class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.UserId)
            .RuleForRequiredGuid("User ID");

        RuleFor(x => x.OldPassword)
            .NotEmpty().WithMessage("Current password is required");

        RuleFor(x => x.NewPassword)
            .RuleForStrongPassword("New password is required");
    }
}
