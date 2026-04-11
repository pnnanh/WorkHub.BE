using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Chat.Domain.Aggregates;
using Chat.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Chat.Application.Commands.RemoveReaction;

internal sealed class RemoveReactionCommandHandler : ICommandHandler<RemoveReactionCommand, Result>
{
    private readonly IChatRoomRepository _chatRoomRepository;
    private readonly IMessageRepository _messageRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IChatUnitOfWork _unitOfWork;

    public RemoveReactionCommandHandler(
        IChatRoomRepository chatRoomRepository,
        IMessageRepository messageRepository,
        ICurrentUserService currentUserService,
        IChatUnitOfWork unitOfWork)
    {
        _chatRoomRepository = chatRoomRepository;
        _messageRepository = messageRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(RemoveReactionCommand request, CancellationToken cancellationToken)
    {
        var message = await _messageRepository.GetByIdAsync(
            MessageId.From(request.MessageId),
            cancellationToken);

        if (message is null)
            return Result.Failure(Error.NotFound(ErrorCodes.MessageNotFound, "Message not found"));

        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var room = await _chatRoomRepository.GetByIdAsync(ChatRoomId.From(message.ChatRoomId), cancellationToken);
        if (room is null)
            return Result.Failure(Error.NotFound(ErrorCodes.ChatRoomNotFound, "Chat room not found"));

        if (!room.IsMember(currentUserId))
            return Result.Failure(Error.Forbidden(ErrorCodes.ChatRoomNotMember, "User is not a member of this room"));

        var removeResult = message.RemoveReaction(currentUserId);
        if (removeResult.IsFailure)
            return removeResult;

        await _messageRepository.UpdateAsync(message, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
