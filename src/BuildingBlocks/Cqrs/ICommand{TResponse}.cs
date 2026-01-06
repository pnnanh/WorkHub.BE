namespace BuildingBlocks.Cqrs;

/// <summary>
/// Marker interface for commands with return value
/// </summary>
/// <typeparam name="TResponse">The type of the response</typeparam>
public interface ICommand<out TResponse> : MediatR.IRequest<TResponse>
{
}
