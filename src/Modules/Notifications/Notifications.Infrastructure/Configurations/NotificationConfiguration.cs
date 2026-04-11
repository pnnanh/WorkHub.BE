using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Notifications.Domain.Aggregates;
using NotificationAggregate = Notifications.Domain.Aggregates.Notification;

namespace Notifications.Infrastructure.Configurations;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<NotificationAggregate>
{
    public void Configure(EntityTypeBuilder<NotificationAggregate> builder)
    {
        builder.ToTable("Notifications");

        builder.HasKey(n => n.Id);

        builder.Property(n => n.Id)
            .HasConversion(
                id => id.Value,
                value => NotificationId.From(value))
            .ValueGeneratedNever();

        builder.Property(n => n.UserId)
            .IsRequired();

        builder.Property(n => n.Type)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(n => n.Priority)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired()
            .HasDefaultValue(SharedKernel.Domain.Enums.NotificationPriority.Medium);

        builder.Property(n => n.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(n => n.Message)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(n => n.Data)
            .HasMaxLength(5000);

        builder.Property(n => n.RelatedEntityType)
            .HasMaxLength(50);

        builder.Property(n => n.RelatedEntityId);

        builder.Property(n => n.IsRead)
            .IsRequired();

        builder.Property(n => n.ReadAt);

        builder.Property(n => n.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(n => n.DeletedAt);

        builder.Property(n => n.CreatedAt)
            .IsRequired();

        builder.Property(n => n.ExpiresAt);

        // Composite indices matching the business doc schema
        builder.HasIndex(n => new { n.UserId, n.IsDeleted })
            .HasDatabaseName("IX_Notifications_UserId_IsDeleted");

        builder.HasIndex(n => new { n.UserId, n.ReadAt })
            .HasDatabaseName("IX_Notifications_UserId_ReadAt");

        builder.HasIndex(n => n.CreatedAt)
            .IsDescending()
            .HasDatabaseName("IX_Notifications_CreatedAt");

        builder.HasIndex(n => n.Type)
            .HasDatabaseName("IX_Notifications_Type");

        // Query filter: exclude soft-deleted notifications
        builder.HasQueryFilter(n => !n.IsDeleted);

        builder.Ignore(n => n.DomainEvents);
    }
}
