using Chat.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chat.Infrastructure.Configurations;

public sealed class MessageReactionConfiguration : IEntityTypeConfiguration<MessageReaction>
{
    public void Configure(EntityTypeBuilder<MessageReaction> builder)
    {
        builder.ToTable("MessageReactions");

        builder.HasKey(r => r.Id);

        builder.Property<Guid>("MessageId_FK").IsRequired();
        builder.Ignore(r => r.MessageId);

        builder.Property(r => r.UserId).IsRequired();

        builder.Property(r => r.Reaction)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(r => r.CreatedAt).IsRequired();

        builder.HasIndex("MessageId_FK");
        builder.HasIndex(r => r.UserId);
    }
}
