using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Chat.Domain.Aggregates;
using Chat.Domain.Repositories;
using SharedKernel.Interfaces;
using MessageAggregate = Chat.Domain.Aggregates.Message;

namespace Chat.Application.Commands.SendMessage;

internal sealed class SendMessageCommandHandler : ICommandHandler<SendMessageCommand, Result<Guid>>
{
    private readonly IChatRoomRepository _chatRoomRepository;
    private readonly IMessageRepository _messageRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public SendMessageCommandHandler(
        IChatRoomRepository chatRoomRepository,
        IMessageRepository messageRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _chatRoomRepository = chatRoomRepository;
        _messageRepository = messageRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(SendMessageCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

        // Verify user is member of room
        var room = await _chatRoomRepository.GetByIdAsync(
            ChatRoomId.From(request.RoomId),
            cancellationToken);

        if (room is null)
            return Result<Guid>.Failure(Error.NotFound("ChatRoom.NotFound", "Chat room not found"));

        if (!room.IsMember(currentUserId))
            return Result<Guid>.Failure(
                Error.Forbidden("ChatRoom.NotMember", "User is not a member of this room"));

        var messageResult = MessageAggregate.Create(
            request.RoomId,
            currentUserId,
            request.Content,
            request.AttachmentUrls);

        if (messageResult.IsFailure)
            return Result<Guid>.Failure(messageResult.Error);

        await _messageRepository.AddAsync(messageResult.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(messageResult.Value.Id.Value);
    }
}
