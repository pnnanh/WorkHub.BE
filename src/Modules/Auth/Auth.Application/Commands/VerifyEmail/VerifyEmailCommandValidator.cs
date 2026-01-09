using FluentValidation;

namespace Auth.Application.Commands.VerifyEmail;

public class VerifyEmailCommandValidator : AbstractValidator<VerifyEmailCommand>
{
    public VerifyEmailCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required");

        RuleFor(x => x.VerificationToken)
            .NotEmpty().WithMessage("Verification token is required");
    }
}
