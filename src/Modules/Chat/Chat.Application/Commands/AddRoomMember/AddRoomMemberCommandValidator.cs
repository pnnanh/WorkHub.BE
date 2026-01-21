using FluentValidation;

namespace Chat.Application.Commands.AddRoomMember;

public sealed class AddRoomMemberCommandValidator : AbstractValidator<AddRoomMemberCommand>
{
    public AddRoomMemberCommandValidator()
    {
        RuleFor(c => c.RoomId)
            .NotEmpty()
            .WithMessage("Room ID is required");

        RuleFor(c => c.UserId)
            .NotEmpty()
            .WithMessage("User ID is required");
    }
}
