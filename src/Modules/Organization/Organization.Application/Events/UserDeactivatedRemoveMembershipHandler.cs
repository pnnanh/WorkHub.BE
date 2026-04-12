using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Organization.Domain.Repositories;

namespace Organization.Application.Events;

public sealed class UserDeactivatedRemoveMembershipHandler : IdempotentDomainEventHandler<UserDeactivatedIntegrationEvent>
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IOrganizationUnitOfWork _unitOfWork;

    public UserDeactivatedRemoveMembershipHandler(
        IOrganizationRepository organizationRepository,
        IOrganizationUnitOfWork unitOfWork,
        IIdempotencyStore idempotency,
        ILogger<UserDeactivatedRemoveMembershipHandler> logger)
        : base(idempotency, logger)
    {
        _organizationRepository = organizationRepository;
        _unitOfWork = unitOfWork;
    }

    protected override async Task<string> HandleCoreAsync(UserDeactivatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var organizations = await _organizationRepository.GetByUserIdAsync(notification.UserId, cancellationToken);
        var updatedCount = 0;

        foreach (var organization in organizations)
        {
            var result = organization.RemoveMemberForSystem(notification.UserId);
            if (result.IsSuccess)
            {
                updatedCount++;
            }
        }

        if (updatedCount > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        Logger.LogInformation(
            "Removed deactivated user {UserId} from {OrganizationCount} organizations",
            notification.UserId,
            updatedCount);

        return $"UserId: {notification.UserId}, OrganizationsUpdated: {updatedCount}";
    }
}