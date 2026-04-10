using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Chat.Domain.Aggregates;
using Chat.Domain.Repositories;

namespace Chat.Application.Commands.UnpinMessage;

internal sealed class UnpinMessageCommandHandler : ICommandHandler<UnpinMessageCommand, Result>
{
    private readonly IMessageRepository _messageRepository;
    private readonly IChatUnitOfWork _unitOfWork;

    public UnpinMessageCommandHandler(
        IMessageRepository messageRepository,
        IChatUnitOfWork unitOfWork)
    {
        _messageRepository = messageRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(UnpinMessageCommand request, CancellationToken cancellationToken)
    {
        var message = await _messageRepository.GetByIdAsync(
            MessageId.From(request.MessageId),
            cancellationToken);

        if (message is null)
            return Result.Failure(Error.NotFound(ErrorCodes.MessageNotFound, "Message not found"));

        var result = message.Unpin();
        if (result.IsFailure)
            return result;

        await _messageRepository.UpdateAsync(message, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
