using Calendar.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Calendar.Infrastructure.Configurations;

public sealed class EventAttendeeConfiguration : IEntityTypeConfiguration<EventAttendee>
{
    public void Configure(EntityTypeBuilder<EventAttendee> builder)
    {
        builder.ToTable("EventAttendees");

        builder.HasKey(a => a.Id);

        // Configure shadow FK property
        builder.Property<Guid>("CalendarEventId_FK")
            .IsRequired();

        // Ignore the actual CalendarEventId property
        builder.Ignore(a => a.CalendarEventId);

        builder.Property(a => a.UserId)
            .IsRequired();

        builder.Property(a => a.ResponseStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(a => a.AddedAt)
            .IsRequired();

        builder.Property(a => a.RespondedAt);

        // Indexes
        builder.HasIndex("CalendarEventId_FK");
        builder.HasIndex(a => a.UserId);
    }
}
