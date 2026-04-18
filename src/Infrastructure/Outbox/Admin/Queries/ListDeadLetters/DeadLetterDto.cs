using BuildingBlocks.Outbox;

namespace Infrastructure.Outbox.Admin.Queries.ListDeadLetters;

public sealed record DeadLetterDto(
    long Id,
    Guid OriginalMessageId,
    string AggregateType,
    Guid AggregateId,
    string EventType,
    DateTime CreatedOnUtc,
    DateTime FailedOnUtc,
    int RetryCount,
    string Error)
{
    public static DeadLetterDto FromEntity(OutboxDeadLetter deadLetter)
    {
        return new DeadLetterDto(
            deadLetter.Id,
            deadLetter.OriginalMessageId,
            deadLetter.AggregateType,
            deadLetter.AggregateId,
            deadLetter.EventType,
            deadLetter.CreatedOnUtc,
            deadLetter.FailedOnUtc,
            deadLetter.RetryCount,
            deadLetter.Error);
    }
}
