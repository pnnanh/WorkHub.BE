using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Teams.Domain.Entities;

namespace Teams.Infrastructure.Configurations;

public sealed class TeamMemberConfiguration : IEntityTypeConfiguration<TeamMember>
{
    public void Configure(EntityTypeBuilder<TeamMember> builder)
    {
        builder.ToTable("TeamMembers");

        builder.HasKey(m => m.Id);

        // Configure shadow FK property
        builder.Property<Guid>("TeamId_FK")
            .IsRequired();

        // Ignore the actual TeamId property
        builder.Ignore(m => m.TeamId);

        builder.Property(m => m.UserId)
            .IsRequired();

        builder.Property(m => m.Role)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(m => m.JoinedAt)
            .IsRequired();

        // Index for querying by team (using shadow property)
        builder.HasIndex("TeamId_FK");

        // Index for querying by user
        builder.HasIndex(m => m.UserId);

        // Unique constraint: one user can have one role per team
        builder.HasIndex("TeamId_FK", nameof(TeamMember.UserId))
            .IsUnique();
    }
}
