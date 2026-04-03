using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Application;
using SharedKernel.Interfaces;
using Chat.Domain.Aggregates;
using Chat.Domain.Repositories;

namespace Chat.Application.Commands.AddRoomMember;

internal sealed class AddRoomMemberCommandHandler : ICommandHandler<AddRoomMemberCommand, Result>
{
    private readonly IChatRoomRepository _chatRoomRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IChatUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public AddRoomMemberCommandHandler(
        IChatRoomRepository chatRoomRepository,
        ICurrentUserService currentUserService,
        IChatUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _chatRoomRepository = chatRoomRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result> Handle(AddRoomMemberCommand request, CancellationToken cancellationToken)
    {
        var chatRoom = await _chatRoomRepository.GetByIdAsync(
            ChatRoomId.From(request.RoomId),
            cancellationToken);

        if (chatRoom is null)
            return Result.Failure(Error.NotFound(ErrorCodes.ChatRoomNotFound, "Chat room not found"));

        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        // Check permissions
        var permissionResult = chatRoom.CanAddMember(currentUserId);
        if (permissionResult.IsFailure)
            return permissionResult;

        var result = chatRoom.AddMember(request.UserId, _dateTimeProvider.UtcNow);
        if (result.IsFailure)
            return result;

        await _chatRoomRepository.UpdateAsync(chatRoom, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
