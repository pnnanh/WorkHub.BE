using FluentValidation;
using SharedKernel.Validation;

namespace Chat.Application.Commands.CreateRoom;

public sealed class CreateRoomCommandValidator : AbstractValidator<CreateRoomCommand>
{
    public CreateRoomCommandValidator()
    {
        RuleFor(x => x.Type)
            .IsInEnum().WithMessage("Invalid room type");

        RuleFor(x => x.Name!)
            .RuleForTitle("Group/Channel name", 100)
            .When(x => x.Type != SharedKernel.Domain.Enums.ChatRoomType.Direct);

        RuleFor(x => x.MemberIds)
            .NotEmpty().WithMessage("At least one member is required")
            .Must(ids => ids.Count >= 2).WithMessage("At least 2 members required");
    }
}
