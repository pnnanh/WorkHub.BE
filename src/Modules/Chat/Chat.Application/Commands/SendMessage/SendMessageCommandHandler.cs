using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Chat.Application.Services;
using Chat.Domain.Aggregates;
using Chat.Domain.Repositories;
using SharedKernel.Application;
using SharedKernel.Interfaces;
using System.Text.RegularExpressions;
using MessageAggregate = Chat.Domain.Aggregates.Message;

namespace Chat.Application.Commands.SendMessage;

internal sealed class SendMessageCommandHandler : ICommandHandler<SendMessageCommand, Result<Guid>>
{
    private readonly IChatRoomRepository _chatRoomRepository;
    private readonly IMessageRepository _messageRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IChatUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IChatSequenceService _sequenceService;

    public SendMessageCommandHandler(
        IChatRoomRepository chatRoomRepository,
        IMessageRepository messageRepository,
        ICurrentUserService currentUserService,
        IChatUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        IChatSequenceService sequenceService)
    {
        _chatRoomRepository = chatRoomRepository;
        _messageRepository = messageRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _sequenceService = sequenceService;
    }

    public async Task<Result<Guid>> Handle(SendMessageCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<Guid>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        // L-2: Client idempotency key deduplication — safe retry on network timeout
        if (request.ClientMessageId.HasValue)
        {
            var existing = await _messageRepository.GetByClientMessageIdAsync(
                request.ClientMessageId.Value, cancellationToken);
            if (existing is not null)
                return Result<Guid>.Success(existing.Id.Value);
        }

        // Verify user is member of room
        var room = await _chatRoomRepository.GetByIdAsync(
            ChatRoomId.From(request.RoomId),
            cancellationToken);

        if (room is null)
            return Result<Guid>.Failure(Error.NotFound(ErrorCodes.ChatRoomNotFound, "Chat room not found"));

        if (!room.IsMember(currentUserId))
            return Result<Guid>.Failure(
                Error.Forbidden(ErrorCodes.ChatRoomNotMember, "User is not a member of this room"));

        // L-1: Assign monotonic per-room sequence number via Redis INCR
        var sequenceNumber = await _sequenceService.NextSequenceAsync(request.RoomId, cancellationToken);

        var messageResult = MessageAggregate.Create(
            request.RoomId,
            currentUserId,
            request.Content,
            _dateTimeProvider.UtcNow,
            sequenceNumber,
            request.ClientMessageId,
            request.AttachmentUrls,
            request.ParentMessageId);

        if (messageResult.IsFailure)
            return Result<Guid>.Failure(messageResult.Error);

        // If replying to a parent message, increment its reply count
        if (request.ParentMessageId.HasValue)
        {
            var parentMessage = await _messageRepository.GetByIdAsync(
                MessageId.From(request.ParentMessageId.Value),
                cancellationToken);

            if (parentMessage is null)
            {
                return Result<Guid>.Failure(
                    Error.NotFound(ErrorCodes.MessageNotFound, "Parent message not found"));
            }

            if (parentMessage.ChatRoomId != request.RoomId)
            {
                return Result<Guid>.Failure(
                    Error.Validation(ErrorCodes.MessageNotFound, "Parent message must belong to the same room"));
            }

            parentMessage.IncrementReplyCount();
        }

        // Extract @mentions and raise events
        var mentionedUserIds = ExtractMentions(request.Content)
            .Where(id => id != currentUserId && room.IsMember(id))
            .Distinct()
            .ToList();

        if (mentionedUserIds.Count > 0)
        {
            messageResult.Value.RaiseMentionEvents(mentionedUserIds);
        }

        await _messageRepository.AddAsync(messageResult.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(messageResult.Value.Id.Value);
    }

    private static List<Guid> ExtractMentions(string content)
    {
        var mentions = new List<Guid>();
        var matches = Regex.Matches(content, @"@([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})");
        foreach (Match match in matches)
        {
            if (Guid.TryParse(match.Groups[1].Value, out var userId))
            {
                mentions.Add(userId);
            }
        }
        return mentions;
    }
}
