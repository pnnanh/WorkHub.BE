using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tasks.Domain.Entities;

namespace Tasks.Infrastructure.Configurations;

public sealed class ChecklistItemConfiguration : IEntityTypeConfiguration<ChecklistItem>
{
    public void Configure(EntityTypeBuilder<ChecklistItem> builder)
    {
        builder.ToTable("ChecklistItems");

        builder.HasKey(c => c.Id);

        builder.Property<Guid>("TaskId_FK")
            .IsRequired();

        builder.Property(c => c.Description)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(c => c.IsCompleted)
            .IsRequired();

        builder.Property(c => c.CompletedBy);

        builder.Property(c => c.CompletedAt);

        builder.Property(c => c.Order)
            .IsRequired();

        builder.Property(c => c.CreatedAt)
            .IsRequired();

        builder.HasIndex("TaskId_FK");
        builder.HasIndex(c => c.Order);
        
        // Note: FK relationship is configured in TaskConfiguration
        // to ensure CASCADE DELETE is properly set
    }
}
