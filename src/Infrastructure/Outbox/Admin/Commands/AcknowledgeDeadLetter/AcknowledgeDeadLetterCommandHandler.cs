using BuildingBlocks.Cqrs;
using BuildingBlocks.Outbox;
using BuildingBlocks.Results;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Outbox.Admin.Commands.AcknowledgeDeadLetter;

internal sealed class AcknowledgeDeadLetterCommandHandler : ICommandHandler<AcknowledgeDeadLetterCommand, Result>
{
    private readonly OutboxDbContext _outboxDbContext;

    public AcknowledgeDeadLetterCommandHandler(OutboxDbContext outboxDbContext)
    {
        _outboxDbContext = outboxDbContext;
    }

    public async Task<Result> Handle(AcknowledgeDeadLetterCommand request, CancellationToken cancellationToken)
    {
        var deadLetter = await _outboxDbContext.OutboxDeadLetters
            .FirstOrDefaultAsync(x => x.Id == request.DeadLetterId, cancellationToken);

        if (deadLetter is null)
        {
            return Result.Failure(
                Error.NotFound(ErrorCodes.GeneralNotFound, "Dead-letter message not found."));
        }

        _outboxDbContext.OutboxDeadLetters.Remove(deadLetter);
        await _outboxDbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
