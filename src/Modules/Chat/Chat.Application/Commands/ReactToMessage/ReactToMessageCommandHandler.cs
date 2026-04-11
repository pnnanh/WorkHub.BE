using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Chat.Domain.Aggregates;
using Chat.Domain.Repositories;
using SharedKernel.Application;
using SharedKernel.Interfaces;

namespace Chat.Application.Commands.ReactToMessage;

internal sealed class ReactToMessageCommandHandler : ICommandHandler<ReactToMessageCommand, Result>
{
    private readonly IChatRoomRepository _chatRoomRepository;
    private readonly IMessageRepository _messageRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IChatUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public ReactToMessageCommandHandler(
        IChatRoomRepository chatRoomRepository,
        IMessageRepository messageRepository,
        ICurrentUserService currentUserService,
        IChatUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _chatRoomRepository = chatRoomRepository;
        _messageRepository = messageRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result> Handle(ReactToMessageCommand request, CancellationToken cancellationToken)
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

        var reactResult = message.AddReaction(currentUserId, request.Reaction, _dateTimeProvider.UtcNow);
        if (reactResult.IsFailure)
            return reactResult;

        await _messageRepository.UpdateAsync(message, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
