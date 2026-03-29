namespace BuildingBlocks.Cqrs;

/// <summary>
/// Backward-compatible adapter alias that delegates to the in-house request sender.
/// </summary>
public sealed class DefaultRequestSenderAdapter : IRequestSender
{
    private readonly CustomRequestSender _sender;

    public DefaultRequestSenderAdapter(CustomRequestSender sender)
    {
        _sender = sender;
    }

    public Task Send(ICommand command, CancellationToken cancellationToken = default)
    {
        return _sender.Send(command, cancellationToken);
    }

    public Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken = default)
    {
        return _sender.Send(command, cancellationToken);
    }

    public Task<TResponse> Send<TResponse>(IQuery<TResponse> query, CancellationToken cancellationToken = default)
    {
        return _sender.Send(query, cancellationToken);
    }
}
