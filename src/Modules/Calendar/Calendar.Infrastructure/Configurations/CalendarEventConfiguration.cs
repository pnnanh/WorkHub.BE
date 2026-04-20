using Calendar.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CalendarEventAggregate = Calendar.Domain.Aggregates.CalendarEvent;

namespace Calendar.Infrastructure.Configurations;

public sealed class CalendarEventConfiguration : IEntityTypeConfiguration<CalendarEventAggregate>
{
    public void Configure(EntityTypeBuilder<CalendarEventAggregate> builder)
    {
        builder.ToTable("CalendarEvents");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasConversion(
                id => id.Value,
                value => CalendarEventId.From(value))
            .ValueGeneratedNever();

        // Add shadow property for FK relationships
        builder.Property<Guid>("Id_Guid")
            .HasColumnName("Id")
            .ValueGeneratedNever();

        builder.HasAlternateKey("Id_Guid");

        builder.Property(e => e.CreatorId)
            .IsRequired();

        builder.Property(e => e.OrganizationId)
            .IsRequired();

        builder.HasIndex(e => e.OrganizationId);

        // Use OwnsOne instead of ComplexProperty for Title
        builder.OwnsOne(e => e.Title, titleBuilder =>
        {
            titleBuilder.Property(t => t.Value)
                .HasColumnName("Title")
                .HasMaxLength(200)
                .IsRequired();
        });

        builder.Property(e => e.Description)
            .HasMaxLength(2000);

        // Use OwnsOne instead of ComplexProperty for TimeRange
        builder.OwnsOne(e => e.TimeRange, rangeBuilder =>
        {
            rangeBuilder.Property(r => r.StartTime)
                .HasColumnName("StartTime")
                .IsRequired();

            rangeBuilder.Property(r => r.EndTime)
                .HasColumnName("EndTime")
                .IsRequired();
        });

        builder.Property(e => e.EventType)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(e => e.Location)
            .HasMaxLength(500);

        builder.Property(e => e.IsAllDay)
            .IsRequired();

        // L-5: IANA timezone identifier
        builder.Property(e => e.TimeZoneId)
            .HasMaxLength(100);

        // L-6: Recurrence rule stored as owned entity (columns on the same table)
        builder.OwnsOne(e => e.Recurrence, recurrenceBuilder =>
        {
            recurrenceBuilder.Property(r => r.Frequency)
                .HasColumnName("Recurrence_Frequency")
                .HasConversion<string>()
                .HasMaxLength(20);

            recurrenceBuilder.Property(r => r.Interval)
                .HasColumnName("Recurrence_Interval")
                .HasDefaultValue(1);

            recurrenceBuilder.Property(r => r.DaysOfWeek)
                .HasColumnName("Recurrence_DaysOfWeek")
                .HasConversion(
                    v => string.Join(",", v),
                    v => v.Split(',', StringSplitOptions.RemoveEmptyEntries)
                          .Select(int.Parse)
                          .ToList() as IReadOnlyList<int>)
                .HasMaxLength(50);

            recurrenceBuilder.Property(r => r.EndDate)
                .HasColumnName("Recurrence_EndDate");

            recurrenceBuilder.Property(r => r.Count)
                .HasColumnName("Recurrence_Count");
        });

        // L-6: Cancelled occurrences stored as a JSON-serialised list on the aggregate
        builder.Property<List<DateTime>>("_cancelledOccurrences")
            .HasColumnName("CancelledOccurrences")
            .HasConversion(
                v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                v => string.IsNullOrEmpty(v)
                    ? new List<DateTime>()
                    : System.Text.Json.JsonSerializer.Deserialize<List<DateTime>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new List<DateTime>())
            .HasMaxLength(4000)
            .HasDefaultValue(null);

        builder.Ignore(e => e.CancelledOccurrences);

        builder.Property(e => e.CreatedAt)
            .IsRequired();

        builder.Property(e => e.UpdatedAt);

        // Navigation to attendees using alternate key
        builder.HasMany<Domain.Entities.EventAttendee>("_attendees")
            .WithOne()
            .HasForeignKey("CalendarEventId_FK")
            .HasPrincipalKey("Id_Guid")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Metadata.FindNavigation("_attendees")!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        // Indexes
        builder.HasIndex(e => e.CreatorId);
        builder.HasIndex(e => e.EventType);

        // Ignore public readonly collection
        builder.Ignore(e => e.Attendees);

        // Ignore domain events collection
        builder.Ignore(e => e.DomainEvents);
    }
}