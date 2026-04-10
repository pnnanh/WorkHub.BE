using FluentValidation;

namespace Auth.Application.Queries.GetVerificationStatus;

public class GetVerificationStatusQueryValidator : AbstractValidator<GetVerificationStatusQuery>
{
    public GetVerificationStatusQueryValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required")
            .EmailAddress().WithMessage("Invalid email format");
    }
}
