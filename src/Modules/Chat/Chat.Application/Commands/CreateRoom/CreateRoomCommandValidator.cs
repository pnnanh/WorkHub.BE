using FluentValidation;

namespace Chat.Application.Commands.CreateRoom;

public sealed class CreateRoomCommandValidator : AbstractValidator<CreateRoomCommand>
{
    public CreateRoomCommandValidator()
    {
        RuleFor(x => x.Type)
            .IsInEnum().WithMessage("Invalid room type");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Group/Channel name is required")
            .MaximumLength(100).WithMessage("Name cannot exceed 100 characters")
            .When(x => x.Type != SharedKernel.Domain.Enums.ChatRoomType.Direct);

        RuleFor(x => x.MemberIds)
            .NotEmpty().WithMessage("At least one member is required")
            .Must(ids => ids.Count >= 2).WithMessage("At least 2 members required");
    }
}
