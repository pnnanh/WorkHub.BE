using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tasks.Domain.Entities;

namespace Tasks.Infrastructure.Configurations;

public sealed class TaskDependencyConfiguration : IEntityTypeConfiguration<TaskDependency>
{
    public void Configure(EntityTypeBuilder<TaskDependency> builder)
    {
        builder.ToTable("TaskDependencies");

        builder.HasKey(d => d.Id);

        builder.Property(d => d.BlockedTaskId).IsRequired();
        builder.Property(d => d.BlockerTaskId).IsRequired();

        // Prevent duplicate edges
        builder.HasIndex(d => new { d.BlockedTaskId, d.BlockerTaskId }).IsUnique();

        builder.HasIndex(d => d.BlockedTaskId);
        builder.HasIndex(d => d.BlockerTaskId);
    }
}
