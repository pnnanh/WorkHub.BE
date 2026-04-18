namespace SharedKernel.Interfaces;

public interface IChatRoomAccessIntegrationService
{
    Task<bool> IsUserMemberAsync(Guid chatRoomId, Guid userId, CancellationToken cancellationToken);
}
