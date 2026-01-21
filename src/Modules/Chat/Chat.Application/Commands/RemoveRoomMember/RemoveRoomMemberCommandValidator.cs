using FluentValidation;

namespace Chat.Application.Commands.RemoveRoomMember;

public sealed class RemoveRoomMemberCommandValidator : AbstractValidator<RemoveRoomMemberCommand>
{
    public RemoveRoomMemberCommandValidator()
    {
        RuleFor(c => c.RoomId)
            .NotEmpty()
            .WithMessage("Room ID is required");

        RuleFor(c => c.UserId)
            .NotEmpty()
            .WithMessage("User ID is required");
    }
}
