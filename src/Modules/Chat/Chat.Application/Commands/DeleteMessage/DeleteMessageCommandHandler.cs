using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Chat.Domain.Aggregates;
using Chat.Domain.Repositories;
using SharedKernel.Application;
using SharedKernel.Interfaces;

namespace Chat.Application.Commands.DeleteMessage;

internal sealed class DeleteMessageCommandHandler : ICommandHandler<DeleteMessageCommand, Result>
{
    private readonly IMessageRepository _messageRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IChatUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public DeleteMessageCommandHandler(
        IMessageRepository messageRepository,
        ICurrentUserService currentUserService,
        IChatUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _messageRepository = messageRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result> Handle(DeleteMessageCommand request, CancellationToken cancellationToken)
    {
        var message = await _messageRepository.GetByIdAsync(
            MessageId.From(request.MessageId),
            cancellationToken);

        if (message is null)
            return Result.Failure(Error.NotFound(ErrorCodes.MessageNotFound, "Message not found"));

        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        if (message.SenderId != currentUserId)
            return Result.Failure(
                Error.Forbidden(ErrorCodes.MessageNotSender, "Only the sender can delete the message"));

        var deleteResult = message.DeleteMessage(_dateTimeProvider.UtcNow);
        if (deleteResult.IsFailure)
            return deleteResult;

        await _messageRepository.UpdateAsync(message, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
