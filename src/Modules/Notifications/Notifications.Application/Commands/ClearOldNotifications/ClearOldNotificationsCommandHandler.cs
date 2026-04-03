using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Notifications.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Notifications.Application.Commands.ClearOldNotifications;

internal sealed class ClearOldNotificationsCommandHandler : ICommandHandler<ClearOldNotificationsCommand, Result<int>>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly INotificationsUnitOfWork _unitOfWork;

    public ClearOldNotificationsCommandHandler(
        INotificationRepository notificationRepository,
        ICurrentUserService currentUserService,
        INotificationsUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<int>> Handle(ClearOldNotificationsCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
        return Result<int>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        // Clear read notifications older than 30 days
        var cutoffDate = DateTime.UtcNow.AddDays(-30);
        var deletedCount = await _notificationRepository.ClearOldReadNotificationsAsync(
            currentUserId,
            cutoffDate,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<int>.Success(deletedCount);
    }
}
