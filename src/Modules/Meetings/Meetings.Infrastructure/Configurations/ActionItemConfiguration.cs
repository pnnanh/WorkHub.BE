using Meetings.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meetings.Infrastructure.Configurations;

public sealed class ActionItemConfiguration : IEntityTypeConfiguration<ActionItem>
{
    public void Configure(EntityTypeBuilder<ActionItem> builder)
    {
        builder.ToTable("ActionItems");

        builder.HasKey(a => a.Id);

        builder.Property<Guid>("MeetingId_FK").IsRequired();
        builder.Ignore(a => a.MeetingId);

        builder.Property(a => a.Description)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(a => a.AssignedToId);
        builder.Property(a => a.DueDate);

        builder.Property(a => a.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(a => a.CompletedAt);

        builder.HasIndex("MeetingId_FK");
        builder.HasIndex(a => a.AssignedToId);
        builder.HasIndex(a => a.Status);
    }
}
