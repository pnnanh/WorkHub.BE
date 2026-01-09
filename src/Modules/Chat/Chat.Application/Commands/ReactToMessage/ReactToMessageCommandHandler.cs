using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Chat.Domain.Aggregates;
using Chat.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Chat.Application.Commands.ReactToMessage;

internal sealed class ReactToMessageCommandHandler : ICommandHandler<ReactToMessageCommand, Result>
{
    private readonly IMessageRepository _messageRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public ReactToMessageCommandHandler(
        IMessageRepository messageRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _messageRepository = messageRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(ReactToMessageCommand request, CancellationToken cancellationToken)
    {
        var message = await _messageRepository.GetByIdAsync(
            MessageId.From(request.MessageId),
            cancellationToken);

        if (message is null)
            return Result.Failure(Error.NotFound("Message.NotFound", "Message not found"));

        var currentUserId = _currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

        var reactResult = message.AddReaction(currentUserId, request.Reaction);
        if (reactResult.IsFailure)
            return reactResult;

        await _messageRepository.UpdateAsync(message, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
