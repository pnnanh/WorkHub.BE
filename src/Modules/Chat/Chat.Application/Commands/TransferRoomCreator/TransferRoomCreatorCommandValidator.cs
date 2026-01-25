using FluentValidation;

namespace Chat.Application.Commands.TransferRoomCreator;

public sealed class TransferRoomCreatorCommandValidator : AbstractValidator<TransferRoomCreatorCommand>
{
    public TransferRoomCreatorCommandValidator()
    {
        RuleFor(x => x.RoomId)
            .NotEmpty()
            .WithMessage("Room ID is required");

        RuleFor(x => x.NewCreatorId)
            .NotEmpty()
            .WithMessage("New creator ID is required");
    }
}
