using BuildingBlocks.Cqrs;
using BuildingBlocks.Outbox;
using BuildingBlocks.Results;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Outbox.Admin.Commands.RetryDeadLetter;

internal sealed class RetryDeadLetterCommandHandler : ICommandHandler<RetryDeadLetterCommand, Result>
{
    private readonly OutboxDbContext _outboxDbContext;

    public RetryDeadLetterCommandHandler(OutboxDbContext outboxDbContext)
    {
        _outboxDbContext = outboxDbContext;
    }

    public async Task<Result> Handle(RetryDeadLetterCommand request, CancellationToken cancellationToken)
    {
        var deadLetter = await _outboxDbContext.OutboxDeadLetters
            .FirstOrDefaultAsync(x => x.Id == request.DeadLetterId, cancellationToken);

        if (deadLetter is null)
        {
            return Result.Failure(
                Error.NotFound(ErrorCodes.GeneralNotFound, "Dead-letter message not found."));
        }

        var outboxMessage = OutboxMessage.Create(
            deadLetter.AggregateType,
            deadLetter.AggregateId,
            deadLetter.EventType,
            deadLetter.EventData,
            deadLetter.CorrelationId,
            deadLetter.CausationId);

        _outboxDbContext.OutboxMessages.Add(outboxMessage);
        _outboxDbContext.OutboxDeadLetters.Remove(deadLetter);

        await _outboxDbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
