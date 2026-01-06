namespace BuildingBlocks.Cqrs;

/// <summary>
/// Marker interface for commands without return value
/// </summary>
public interface ICommand : MediatR.IRequest
{
}
