using Meetings.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meetings.Infrastructure.Configurations;

public sealed class MeetingAttendeeConfiguration : IEntityTypeConfiguration<MeetingAttendee>
{
    public void Configure(EntityTypeBuilder<MeetingAttendee> builder)
    {
        builder.ToTable("MeetingAttendees");

        builder.HasKey(a => a.Id);

        builder.Property<Guid>("MeetingId_FK").IsRequired();
        builder.Ignore(a => a.MeetingId);

        builder.Property(a => a.UserId).IsRequired();
        builder.Property(a => a.IsRequired).IsRequired();

        builder.Property(a => a.ResponseStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(a => a.JoinedAt);
        builder.Property(a => a.LeftAt);

        builder.HasIndex("MeetingId_FK");
        builder.HasIndex(a => a.UserId);
    }
}
