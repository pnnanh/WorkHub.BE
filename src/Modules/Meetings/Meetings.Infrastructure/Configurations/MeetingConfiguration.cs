using Meetings.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MeetingAggregate = Meetings.Domain.Aggregates.Meeting;

namespace Meetings.Infrastructure.Configurations;

public sealed class MeetingConfiguration : IEntityTypeConfiguration<MeetingAggregate>
{
    public void Configure(EntityTypeBuilder<MeetingAggregate> builder)
    {
        builder.ToTable("Meetings");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Id)
            .HasConversion(
                id => id.Value,
                value => MeetingId.From(value))
            .ValueGeneratedNever();

        // Shadow property for FK relationships
        builder.Property<Guid>("Id_Guid")
            .HasColumnName("Id")
            .ValueGeneratedNever();

        builder.HasAlternateKey("Id_Guid");

        builder.Property(m => m.OrganizerId)
            .IsRequired();

        builder.Property(m => m.OrganizationId)
            .IsRequired();

        builder.Property(m => m.TeamId);

        builder.OwnsOne(m => m.Title, titleBuilder =>
        {
            titleBuilder.Property(t => t.Value)
                .HasColumnName("Title")
                .HasMaxLength(200)
                .IsRequired();
        });

        builder.Property(m => m.Description)
            .HasMaxLength(2000);

        builder.Property(m => m.StartTime)
            .IsRequired();

        builder.Property(m => m.EndTime)
            .IsRequired();

        builder.Property(m => m.ActualStartTime);
        builder.Property(m => m.ActualEndTime);

        builder.Property(m => m.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(m => m.Location)
            .HasMaxLength(500);

        builder.Property(m => m.MeetingUrl)
            .HasMaxLength(500);

        builder.Property(m => m.Minutes)
            .HasMaxLength(10000);

        builder.Property(m => m.CreatedAt)
            .IsRequired();

        builder.Property(m => m.UpdatedAt);

        // Navigations
        builder.HasMany<Domain.Entities.MeetingAttendee>("_attendees")
            .WithOne()
            .HasForeignKey("MeetingId_FK")
            .HasPrincipalKey("Id_Guid")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany<Domain.Entities.AgendaItem>("_agendaItems")
            .WithOne()
            .HasForeignKey("MeetingId_FK")
            .HasPrincipalKey("Id_Guid")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany<Domain.Entities.ActionItem>("_actionItems")
            .WithOne()
            .HasForeignKey("MeetingId_FK")
            .HasPrincipalKey("Id_Guid")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Metadata.FindNavigation("_attendees")!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
        builder.Metadata.FindNavigation("_agendaItems")!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
        builder.Metadata.FindNavigation("_actionItems")!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        // Indexes
        builder.HasIndex(m => m.OrganizerId);
        builder.HasIndex(m => m.OrganizationId);
        builder.HasIndex(m => m.TeamId);
        builder.HasIndex(m => m.StartTime);
        builder.HasIndex(m => m.Status);

        // Ignore collections
        builder.Ignore(m => m.Attendees);
        builder.Ignore(m => m.AgendaItems);
        builder.Ignore(m => m.ActionItems);
        builder.Ignore(m => m.DomainEvents);
    }
}
