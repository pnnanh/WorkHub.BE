namespace BuildingBlocks.Cqrs;

/// <summary>
/// Internal request sender abstraction used to decouple application code from external mediator libraries.
/// </summary>
public interface IRequestSender
{
    Task Send(ICommand command, CancellationToken cancellationToken = default);

    Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken = default);

    Task<TResponse> Send<TResponse>(IQuery<TResponse> query, CancellationToken cancellationToken = default);
}
