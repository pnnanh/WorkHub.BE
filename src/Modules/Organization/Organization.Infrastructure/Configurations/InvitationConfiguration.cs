using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Organization.Domain.Entities;
using SharedKernel.Domain.Enums;

namespace Organization.Infrastructure.Configurations;

public sealed class InvitationConfiguration : IEntityTypeConfiguration<Invitation>
{
    public void Configure(EntityTypeBuilder<Invitation> builder)
    {
        builder.ToTable("Invitations");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Id)
            .IsRequired()
            .ValueGeneratedNever();

        // Shadow FK property to connect to Organization (matches OrganizationConfiguration pattern)
        builder.Property<Guid>("OrganizationId_FK")
            .IsRequired();

        // The OrganizationId property is for in-memory use; FK uses shadow property
        builder.Ignore(i => i.OrganizationId);

        builder.Property(i => i.Email)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(i => i.InvitedByUserId)
            .IsRequired();

        builder.Property(i => i.Role)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(i => i.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(i => i.ExpiresAt)
            .IsRequired();

        builder.Property(i => i.ResendCount)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(i => i.CreatedAt)
            .IsRequired();

        // Indexes
        builder.HasIndex("OrganizationId_FK");
        builder.HasIndex("OrganizationId_FK", nameof(Invitation.Email));
        builder.HasIndex(i => i.Status);

        // Only one active (Pending) invitation per email per organization
        builder.HasIndex("OrganizationId_FK", nameof(Invitation.Email), nameof(Invitation.Status));
    }
}
