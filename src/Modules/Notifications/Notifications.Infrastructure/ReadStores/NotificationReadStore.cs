using Microsoft.EntityFrameworkCore;
using Notifications.Application.Queries.GetNotifications;
using Notifications.Application.Queries.GetNotificationStatistics;
using Notifications.Application.ReadStores;
using Notifications.Infrastructure.EF;
using SharedKernel.Domain.Enums;

namespace Notifications.Infrastructure.ReadStores;

public sealed class NotificationReadStore : INotificationReadStore
{
    private readonly NotificationsDbContext _context;

    public NotificationReadStore(NotificationsDbContext context)
    {
        _context = context;
    }

    public async Task<List<NotificationDto>> GetByUserAsync(
        Guid userId,
        bool onlyUnread,
        NotificationType? type,
        int pageSize,
        int pageNumber,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Notifications
            .Where(n => n.UserId == userId);

        if (onlyUnread)
            query = query.Where(n => !n.IsRead);

        if (type.HasValue)
            query = query.Where(n => n.Type == type.Value);

        return await query
            .OrderByDescending(n => n.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(n => new NotificationDto(
                n.Id.Value,
                n.Type,
                n.Priority,
                n.Title,
                n.Message,
                n.Data,
                n.RelatedEntityType,
                n.RelatedEntityId,
                n.IsRead,
                n.ReadAt,
                n.CreatedAt,
                n.ExpiresAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetUnreadCountAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Notifications
            .CountAsync(n => n.UserId == userId && !n.IsRead, cancellationToken);
    }

    public async Task<NotificationStatisticsDto> GetStatisticsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var today = DateTime.UtcNow.Date;

        var notifications = await _context.Notifications
            .Where(n => n.UserId == userId)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Total = g.Count(),
                Unread = g.Count(n => !n.IsRead),
                Read = g.Count(n => n.IsRead),
                Today = g.Count(n => n.CreatedAt >= today)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var byType = await _context.Notifications
            .Where(n => n.UserId == userId)
            .GroupBy(n => n.Type)
            .Select(g => new { Type = g.Key.ToString(), Count = g.Count() })
            .ToDictionaryAsync(x => x.Type, x => x.Count, cancellationToken);

        return new NotificationStatisticsDto(
            TotalNotifications: notifications?.Total ?? 0,
            UnreadNotifications: notifications?.Unread ?? 0,
            ReadNotifications: notifications?.Read ?? 0,
            TodayNotifications: notifications?.Today ?? 0,
            NotificationsByType: byType);
    }
}
