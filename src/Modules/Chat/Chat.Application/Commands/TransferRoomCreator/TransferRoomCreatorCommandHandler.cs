using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Chat.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Chat.Application.Commands.TransferRoomCreator;

internal sealed class TransferRoomCreatorCommandHandler : ICommandHandler<TransferRoomCreatorCommand, Result>
{
    private readonly IChatRoomRepository _chatRoomRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IChatUnitOfWork _unitOfWork;

    public TransferRoomCreatorCommandHandler(
        IChatRoomRepository chatRoomRepository,
        ICurrentUserService currentUserService,
        IChatUnitOfWork unitOfWork)
    {
        _chatRoomRepository = chatRoomRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(TransferRoomCreatorCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var room = await _chatRoomRepository.GetByIdAsync(
            Chat.Domain.Aggregates.ChatRoomId.From(request.RoomId),
            cancellationToken);

        if (room is null)
            return Result.Failure(Error.NotFound(ErrorCodes.ChatRoomNotFound, "Chat room not found"));

        var result = room.TransferCreator(currentUserId, request.NewCreatorId);
        if (result.IsFailure)
            return result;

        await _chatRoomRepository.UpdateAsync(room, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
