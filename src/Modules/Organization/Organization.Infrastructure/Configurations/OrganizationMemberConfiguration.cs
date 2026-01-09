using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Organization.Domain.Entities;

namespace Organization.Infrastructure.Configurations;

public sealed class OrganizationMemberConfiguration : IEntityTypeConfiguration<OrganizationMember>
{
    public void Configure(EntityTypeBuilder<OrganizationMember> builder)
    {
        builder.ToTable("OrganizationMembers");

        builder.HasKey(m => m.Id);

        // Configure shadow FK property
        builder.Property<Guid>("OrganizationId_FK")
            .IsRequired();

        // The actual OrganizationId property is not mapped as FK
        builder.Ignore(m => m.OrganizationId);

        builder.Property(m => m.UserId)
            .IsRequired();

        builder.Property(m => m.Role)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(m => m.JoinedAt)
            .IsRequired();

        // Index for querying by organization (using shadow property)
        builder.HasIndex("OrganizationId_FK");

        // Index for querying by user
        builder.HasIndex(m => m.UserId);

        // Unique constraint: one user can have one role per organization
        builder.HasIndex("OrganizationId_FK", nameof(OrganizationMember.UserId))
            .IsUnique();
    }
}
