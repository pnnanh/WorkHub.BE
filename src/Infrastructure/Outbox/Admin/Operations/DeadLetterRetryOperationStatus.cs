namespace Infrastructure.Outbox.Admin.Operations;

public enum DeadLetterRetryOperationStatus
{
    Pending = 0,
    Running = 1,
    Completed = 2,
    Failed = 3
}
