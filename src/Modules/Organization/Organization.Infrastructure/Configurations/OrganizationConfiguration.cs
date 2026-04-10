using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrganizationAggregate = Organization.Domain.Aggregates.Organization;

namespace Organization.Infrastructure.Configurations;

public sealed class OrganizationConfiguration : IEntityTypeConfiguration<OrganizationAggregate>
{
    public void Configure(EntityTypeBuilder<OrganizationAggregate> builder)
    {
        builder.ToTable("Organizations");

        builder.HasKey(o => o.Id);

        // Store OrganizationId as its underlying Guid value (no conversion)
        builder.Property(o => o.Id)
            .HasConversion(
                id => id.Value,
                value => new Domain.Aggregates.OrganizationId(value))
            .ValueGeneratedNever();

        // Add shadow property for FK relationships
        builder.Property<Guid>("Id_Guid")
            .HasColumnName("Id")  // Map to same column
            .ValueGeneratedNever();

        // Configure alternate key for relationships
        builder.HasAlternateKey("Id_Guid");

        builder.ComplexProperty(o => o.Name, nameBuilder =>
        {
            nameBuilder.Property(n => n.Value)
                .HasColumnName("Name")
                .HasMaxLength(100)
                .IsRequired();
        });

        builder.Property(o => o.Description)
            .HasMaxLength(500);

        builder.Property(o => o.Industry)
            .HasMaxLength(100);

        builder.Property(o => o.LogoUrl)
            .HasMaxLength(500);

        builder.Property(o => o.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(o => o.CreatedAt)
            .IsRequired();

        builder.Property(o => o.UpdatedAt);

        // Configure members using alternate key
        builder.HasMany<Domain.Entities.OrganizationMember>("_members")
            .WithOne()
            .HasForeignKey("OrganizationId_FK")
            .HasPrincipalKey("Id_Guid")  // Use the Guid shadow property
            .OnDelete(DeleteBehavior.Cascade);

        builder.Metadata.FindNavigation("_members")!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        // Configure invitations using alternate key
        builder.HasMany<Domain.Entities.Invitation>("_invitations")
            .WithOne()
            .HasForeignKey("OrganizationId_FK")
            .HasPrincipalKey("Id_Guid")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Metadata.FindNavigation("_invitations")!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        // Ignore public readonly collection
        builder.Ignore(o => o.Members);
        builder.Ignore(o => o.Invitations);

        // Ignore domain events collection
        builder.Ignore(o => o.DomainEvents);
    }
}
