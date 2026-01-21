using FluentValidation;

namespace Chat.Application.Commands.LeaveRoom;

public sealed class LeaveRoomCommandValidator : AbstractValidator<LeaveRoomCommand>
{
    public LeaveRoomCommandValidator()
    {
        RuleFor(c => c.RoomId)
            .NotEmpty()
            .WithMessage("Room ID is required");
    }
}
