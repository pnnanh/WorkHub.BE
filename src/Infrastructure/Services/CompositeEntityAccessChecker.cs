namespace Infrastructure.Services;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SharedKernel.Interfaces;

/// <summary>
/// Delegates entity access checks to the appropriate module's integration service.
/// Fail-closed: unknown entity types return false.
/// </summary>
public sealed class CompositeEntityAccessChecker : IEntityAccessChecker
{
    private readonly IOrganizationMembershipIntegrationService _orgMembership;
    private readonly ITeamMembershipIntegrationService _teamMembership;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<CompositeEntityAccessChecker> _logger;

    public CompositeEntityAccessChecker(
        IOrganizationMembershipIntegrationService orgMembership,
        ITeamMembershipIntegrationService teamMembership,
        IServiceProvider serviceProvider,
        ILogger<CompositeEntityAccessChecker> logger)
    {
        _orgMembership = orgMembership;
        _teamMembership = teamMembership;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task<bool> CanAccessEntityAsync(
        Guid userId, string entityType, Guid entityId, CancellationToken cancellationToken)
    {
        return entityType switch
        {
            "Organization" => await _orgMembership.IsUserMemberOfOrganizationAsync(
                entityId, userId, cancellationToken),

            "Team" => await _teamMembership.IsUserMemberOfTeamAsync(
                entityId, userId, cancellationToken),

            // Module-specific checks via scoped resolution
            "Task" => await CheckViaServiceAsync<ITaskAccessIntegrationService>(
                s => s.CanUserAccessTaskAsync(entityId, userId, cancellationToken)),
            
            "Meeting" => await CheckViaServiceAsync<IMeetingAccessIntegrationService>(
                s => s.IsUserAttendeeAsync(entityId, userId, cancellationToken)),
            
            "ChatRoom" => await CheckViaServiceAsync<IChatRoomAccessIntegrationService>(
                s => s.IsUserMemberAsync(entityId, userId, cancellationToken)),
            
            "CalendarEvent" => await CheckViaServiceAsync<ICalendarAccessIntegrationService>(
                s => s.IsUserParticipantAsync(entityId, userId, cancellationToken)),

            _ => LogAndDeny(entityType, entityId, userId)
        };
    }

    private async Task<bool> CheckViaServiceAsync<TService>(
        Func<TService, Task<bool>> check) where TService : class
    {
        var service = _serviceProvider.GetService<TService>();
        if (service is null) return false; // Fail closed
        return await check(service);
    }

    private bool LogAndDeny(string entityType, Guid entityId, Guid userId)
    {
        _logger.LogWarning(
            "Unknown entity type {EntityType} for entity {EntityId}, denying access for user {UserId}",
            entityType, entityId, userId);
        return false;
    }
}
