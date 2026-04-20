using Chat.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MessageAggregate = Chat.Domain.Aggregates.Message;

namespace Chat.Infrastructure.Configurations;

public sealed class MessageConfiguration : IEntityTypeConfiguration<MessageAggregate>
{
    public void Configure(EntityTypeBuilder<MessageAggregate> builder)
    {
        builder.ToTable("Messages");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Id)
            .HasConversion(
                id => id.Value,
                value => MessageId.From(value))
            .ValueGeneratedNever();

        builder.Property<Guid>("Id_Guid")
            .HasColumnName("Id")
            .ValueGeneratedNever();

        builder.HasAlternateKey("Id_Guid");

        builder.Property(m => m.ChatRoomId)
            .IsRequired();

        builder.Property(m => m.SenderId)
            .IsRequired();

        builder.OwnsOne(m => m.Content, contentBuilder =>
        {
            contentBuilder.Property(c => c.Value)
                .HasColumnName("Content")
                .HasMaxLength(5000)
                .IsRequired();
        });

        var attachmentUrlsProperty = builder.Property(m => m.AttachmentUrls)
            .HasConversion(
                v => string.Join(";", v),
                v => v.Split(";", StringSplitOptions.RemoveEmptyEntries).ToList())
            .HasColumnType("nvarchar(max)");

        attachmentUrlsProperty.Metadata.SetValueComparer(
            new ValueComparer<List<string>>(
                (c1, c2) => c1!.SequenceEqual(c2!),
                c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
                c => c.ToList()));

        builder.Property(m => m.SentAt)
            .IsRequired();

        builder.Property(m => m.EditedAt);
        builder.Property(m => m.IsDeleted).IsRequired();
        builder.Property(m => m.IsPinned).IsRequired();
        builder.Property(m => m.PinnedById);
        builder.Property(m => m.PinnedAt);

        // L-1: per-room monotonic sequence number (Redis INCR)
        builder.Property(m => m.SequenceNumber).IsRequired().HasDefaultValue(0L);

        // L-2: client-provided idempotency key for safe message retries
        builder.Property(m => m.ClientMessageId);

        builder.HasMany<Domain.Entities.MessageReaction>("_reactions")
            .WithOne()
            .HasForeignKey("MessageId_FK")
            .HasPrincipalKey("Id_Guid")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Metadata.FindNavigation("_reactions")!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(m => m.ChatRoomId);
        builder.HasIndex(m => m.SenderId);
        builder.HasIndex(m => m.SentAt);
        // Support ordering by sequence within a room
        builder.HasIndex(m => new { m.ChatRoomId, m.SequenceNumber }).IsUnique();
        // Support idempotency lookups
        builder.HasIndex(m => m.ClientMessageId)
            .HasFilter("[ClientMessageId] IS NOT NULL");

        builder.Ignore(m => m.Reactions);
        builder.Ignore(m => m.DomainEvents);
    }
}
