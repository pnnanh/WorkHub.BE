using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Teams.Domain.Aggregates;
using TeamAggregate = Teams.Domain.Aggregates.Team;

namespace Teams.Infrastructure.Configurations;

public sealed class TeamConfiguration : IEntityTypeConfiguration<TeamAggregate>
{
    public void Configure(EntityTypeBuilder<TeamAggregate> builder)
    {
        builder.ToTable("Teams");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Id)
            .HasConversion(
                id => id.Value,
                value => TeamId.From(value))
            .ValueGeneratedNever();

        // Add shadow property for FK relationships
        builder.Property<Guid>("Id_Guid")
            .HasColumnName("Id")
            .ValueGeneratedNever();

        // Configure alternate key for relationships
        builder.HasAlternateKey("Id_Guid");

        builder.Property(t => t.OrganizationId)
            .IsRequired();

        builder.ComplexProperty(t => t.Name, nameBuilder =>
        {
            nameBuilder.Property(n => n.Value)
                .HasColumnName("Name")
                .HasMaxLength(100)
                .IsRequired();
        });

        builder.Property(t => t.Description)
            .HasMaxLength(500);

        builder.Property(t => t.LeadId)
            .IsRequired();

        builder.Property(t => t.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(t => t.CreatedAt)
            .IsRequired();

        builder.Property(t => t.UpdatedAt);

        // Navigation to members using alternate key
        builder.HasMany<Domain.Entities.TeamMember>("_members")
            .WithOne()
            .HasForeignKey("TeamId_FK")
            .HasPrincipalKey("Id_Guid")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Metadata.FindNavigation("_members")!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        // Indexes
        builder.HasIndex(t => t.OrganizationId);
        builder.HasIndex(t => t.LeadId);

        // Ignore public readonly collection
        builder.Ignore(t => t.Members);

        // Ignore domain events collection
        builder.Ignore(t => t.DomainEvents);
    }
}
