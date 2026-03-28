using BuildingBlocks.Persistence;
using Calendar.Application;
using Calendar.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Interfaces;
using CalendarEventAggregate = Calendar.Domain.Aggregates.CalendarEvent;

namespace Calendar.Infrastructure.EF;

public sealed class CalendarDbContext : DbContext, ICalendarUnitOfWork
{
    public DbSet<CalendarEventAggregate> CalendarEvents => Set<CalendarEventAggregate>();
    public DbSet<EventAttendee> EventAttendees => Set<EventAttendee>();

    public CalendarDbContext(DbContextOptions<CalendarDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("calendar");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CalendarDbContext).Assembly);
        modelBuilder.ApplyRowVersionToAggregateRoots();
        base.OnModelCreating(modelBuilder);
    }
}
