using BuildingBlocks.Domain;

namespace Meetings.Domain.Entities;

public sealed class AgendaItem : Entity<Guid>
{
    public Guid MeetingId { get; private set; }
    public string Title { get; private set; } = null!;
    public string? Description { get; private set; }
    public int DurationMinutes { get; private set; }
    public int Order { get; private set; }

    private AgendaItem() { } // EF Core

    internal AgendaItem(
        Guid id,
        Guid meetingId,
        string title,
        string? description,
        int durationMinutes,
        int order) : base(id)
    {
        MeetingId = meetingId;
        Title = title;
        Description = description;
        DurationMinutes = durationMinutes;
        Order = order;
    }

    internal void Update(string title, string? description, int durationMinutes)
    {
        Title = title;
        Description = description;
        DurationMinutes = durationMinutes;
    }

    internal void UpdateOrder(int newOrder)
    {
        Order = newOrder;
    }
}
