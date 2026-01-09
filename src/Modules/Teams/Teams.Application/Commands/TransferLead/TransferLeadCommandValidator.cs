using FluentValidation;

namespace Teams.Application.Commands.TransferLead;

public sealed class TransferLeadCommandValidator : AbstractValidator<TransferLeadCommand>
{
    public TransferLeadCommandValidator()
    {
        RuleFor(x => x.TeamId)
            .NotEmpty().WithMessage("Team ID is required");

        RuleFor(x => x.NewLeadId)
            .NotEmpty().WithMessage("New lead ID is required");
    }
}
