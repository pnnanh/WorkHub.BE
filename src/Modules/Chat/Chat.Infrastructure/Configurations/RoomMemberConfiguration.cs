using Chat.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chat.Infrastructure.Configurations;

public sealed class RoomMemberConfiguration : IEntityTypeConfiguration<RoomMember>
{
    public void Configure(EntityTypeBuilder<RoomMember> builder)
    {
        builder.ToTable("RoomMembers");

        builder.HasKey(m => m.Id);

        builder.Property<Guid>("ChatRoomId_FK").IsRequired();
        builder.Ignore(m => m.ChatRoomId);

        builder.Property(m => m.UserId).IsRequired();

        builder.Property(m => m.Role)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(m => m.JoinedAt).IsRequired();
        builder.Property(m => m.LastReadMessageId);
        builder.Property(m => m.IsMuted).IsRequired();
        builder.Property(m => m.MutedUntil);

        builder.HasIndex("ChatRoomId_FK");
        builder.HasIndex(m => m.UserId);
    }
}
