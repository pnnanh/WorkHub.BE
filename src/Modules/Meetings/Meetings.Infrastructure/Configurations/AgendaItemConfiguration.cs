using Meetings.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meetings.Infrastructure.Configurations;

public sealed class AgendaItemConfiguration : IEntityTypeConfiguration<AgendaItem>
{
    public void Configure(EntityTypeBuilder<AgendaItem> builder)
    {
        builder.ToTable("AgendaItems");

        builder.HasKey(a => a.Id);

        builder.Property<Guid>("MeetingId_FK").IsRequired();
        builder.Ignore(a => a.MeetingId);

        builder.Property(a => a.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(a => a.Description)
            .HasMaxLength(1000);

        builder.Property(a => a.DurationMinutes).IsRequired();
        builder.Property(a => a.Order).IsRequired();

        builder.HasIndex("MeetingId_FK");
        builder.HasIndex(a => a.Order);
    }
}
