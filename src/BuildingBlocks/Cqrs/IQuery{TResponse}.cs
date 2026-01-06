namespace BuildingBlocks.Cqrs;

/// <summary>
/// Marker interface for queries
/// </summary>
/// <typeparam name="TResponse">The type of the response</typeparam>
public interface IQuery<out TResponse> : MediatR.IRequest<TResponse>
{
}
