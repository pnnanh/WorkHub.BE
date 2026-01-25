using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Chat.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Chat.Application.Commands.TransferRoomCreator;

internal sealed class TransferRoomCreatorCommandHandler : ICommandHandler<TransferRoomCreatorCommand, Result>
{
    private readonly IChatRoomRepository _chatRoomRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public TransferRoomCreatorCommandHandler(
        IChatRoomRepository chatRoomRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _chatRoomRepository = chatRoomRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(TransferRoomCreatorCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

        var room = await _chatRoomRepository.GetByIdAsync(
            Chat.Domain.Aggregates.ChatRoomId.From(request.RoomId),
            cancellationToken);

        if (room is null)
            return Result.Failure(Error.NotFound("ChatRoom.NotFound", "Chat room not found"));

        var result = room.TransferCreator(currentUserId, request.NewCreatorId);
        if (result.IsFailure)
            return result;

        await _chatRoomRepository.UpdateAsync(room, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
