namespace BuildingBlocks.Cqrs;

/// <summary>
/// Handler interface for commands without return value
/// </summary>
/// <typeparam name="TCommand">The type of command to handle</typeparam>
public interface ICommandHandler<in TCommand> : MediatR.IRequestHandler<TCommand>
    where TCommand : ICommand
{
}

/// <summary>
/// Handler interface for commands with return value
/// </summary>
/// <typeparam name="TCommand">The type of command to handle</typeparam>
/// <typeparam name="TResponse">The type of the response</typeparam>
public interface ICommandHandler<in TCommand, TResponse> : MediatR.IRequestHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
}
