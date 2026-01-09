using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tasks.Domain.Entities;

namespace Tasks.Infrastructure.Configurations;

public sealed class TaskCommentConfiguration : IEntityTypeConfiguration<TaskComment>
{
    public void Configure(EntityTypeBuilder<TaskComment> builder)
    {
        builder.ToTable("TaskComments");

        builder.HasKey(c => c.Id);

        // Configure shadow FK property
        builder.Property<Guid>("TaskId_FK")
            .IsRequired();

        // Ignore the actual TaskId property
        builder.Ignore(c => c.TaskId);

        builder.Property(c => c.UserId)
            .IsRequired();

        builder.Property(c => c.Content)
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(c => c.CreatedAt)
            .IsRequired();

        // Index for querying by task (using shadow property)
        builder.HasIndex("TaskId_FK");

        // Index for querying by user
        builder.HasIndex(c => c.UserId);
    }
}
