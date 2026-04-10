using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tasks.Domain.Entities;

namespace Tasks.Infrastructure.Configurations;

public sealed class TaskLabelConfiguration : IEntityTypeConfiguration<TaskLabel>
{
    public void Configure(EntityTypeBuilder<TaskLabel> builder)
    {
        builder.ToTable("TaskLabels");

        builder.HasKey(l => l.Id);

        builder.Property<Guid>("TaskId_FK")
            .IsRequired();

        builder.Property(l => l.Name)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(l => l.Color)
            .HasMaxLength(7);

        builder.Property(l => l.CreatedAt)
            .IsRequired();

        builder.HasIndex("TaskId_FK");
    }
}
