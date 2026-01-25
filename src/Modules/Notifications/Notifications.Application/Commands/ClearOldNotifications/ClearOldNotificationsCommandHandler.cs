using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Notifications.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Notifications.Application.Commands.ClearOldNotifications;

internal sealed class ClearOldNotificationsCommandHandler : ICommandHandler<ClearOldNotificationsCommand, Result<int>>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public ClearOldNotificationsCommandHandler(
        INotificationRepository notificationRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<int>> Handle(ClearOldNotificationsCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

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
