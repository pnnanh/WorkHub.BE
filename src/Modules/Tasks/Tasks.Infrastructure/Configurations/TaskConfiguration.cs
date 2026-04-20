using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tasks.Domain.Aggregates;
using TaskAggregate = Tasks.Domain.Aggregates.Task;

namespace Tasks.Infrastructure.Configurations;

public sealed class TaskConfiguration : IEntityTypeConfiguration<TaskAggregate>
{
    public void Configure(EntityTypeBuilder<TaskAggregate> builder)
    {
        builder.ToTable("Tasks");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Id)
            .HasConversion(
                id => id.Value,
                value => TaskId.From(value))
            .ValueGeneratedNever();

        // Add shadow property for FK relationships
        builder.Property<Guid>("Id_Guid")
            .HasColumnName("Id")
            .ValueGeneratedNever();

        // Configure alternate key for relationships
        builder.HasAlternateKey("Id_Guid");

        builder.Property(t => t.OrganizationId)
            .IsRequired();

        builder.Property(t => t.TeamId);

        builder.ComplexProperty(t => t.Title, titleBuilder =>
        {
            titleBuilder.Property(n => n.Value)
                .HasColumnName("Title")
                .HasMaxLength(200)
                .IsRequired();
        });

        builder.Property(t => t.Description)
            .HasMaxLength(2000);

        builder.Property(t => t.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(t => t.Priority)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(t => t.CreatorId)
            .IsRequired();

        builder.Property(t => t.AssigneeId);

        builder.Property(t => t.DueDate);

        builder.Property(t => t.CompletedAt);

        // L-7: overdue detection flag — prevents re-raising the event every run
        builder.Property(t => t.IsOverdue).IsRequired().HasDefaultValue(false);

        builder.Property(t => t.CreatedAt)
            .IsRequired();

        builder.Property(t => t.UpdatedAt);

        // Navigation to comments using alternate key
        builder.HasMany<Domain.Entities.TaskComment>("_comments")
            .WithOne()
            .HasForeignKey("TaskId_FK")
            .HasPrincipalKey("Id_Guid")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Metadata.FindNavigation("_comments")!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        // Navigation to checklist items using alternate key
        builder.HasMany<Domain.Entities.ChecklistItem>("_checklistItems")
            .WithOne()
            .HasForeignKey("TaskId_FK")
            .HasPrincipalKey("Id_Guid")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Metadata.FindNavigation("_checklistItems")!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        // Navigation to labels using alternate key
        builder.HasMany<Domain.Entities.TaskLabel>("_labels")
            .WithOne()
            .HasForeignKey("TaskId_FK")
            .HasPrincipalKey("Id_Guid")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Metadata.FindNavigation("_labels")!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        // L-4: task dependency (blocker) relationships
        builder.HasMany<Domain.Entities.TaskDependency>("_blockers")
            .WithOne()
            .HasForeignKey(d => d.BlockedTaskId)
            .HasPrincipalKey("Id_Guid")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Metadata.FindNavigation("_blockers")!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        // Indexes
        builder.HasIndex(t => t.OrganizationId);
        builder.HasIndex(t => t.TeamId);
        builder.HasIndex(t => t.CreatorId);
        builder.HasIndex(t => t.AssigneeId);
        builder.HasIndex(t => t.Status);
        builder.HasIndex(t => t.DueDate);
        builder.HasIndex(t => new { t.DueDate, t.IsOverdue, t.Status }); // For overdue detection query

        // Ignore public readonly collections
        builder.Ignore(t => t.Comments);
        builder.Ignore(t => t.ChecklistItems);
        builder.Ignore(t => t.Labels);
        builder.Ignore(t => t.Blockers);

        // Ignore domain events collection
        builder.Ignore(t => t.DomainEvents);
    }
}
