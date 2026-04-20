using Chat.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ChatRoomAggregate = Chat.Domain.Aggregates.ChatRoom;

namespace Chat.Infrastructure.Configurations;

public sealed class ChatRoomConfiguration : IEntityTypeConfiguration<ChatRoomAggregate>
{
    public void Configure(EntityTypeBuilder<ChatRoomAggregate> builder)
    {
        builder.ToTable("ChatRooms");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id)
            .HasConversion(
                id => id.Value,
                value => ChatRoomId.From(value))
            .ValueGeneratedNever();

        builder.Property<Guid>("Id_Guid")
            .HasColumnName("Id")
            .ValueGeneratedNever();

        builder.HasAlternateKey("Id_Guid");

        builder.Property(r => r.Name)
            .HasMaxLength(100);

        builder.Property(r => r.Type)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(r => r.CreatorId)
            .IsRequired();

        builder.Property(r => r.OrganizationId)
            .IsRequired();

        builder.HasIndex(r => r.OrganizationId);

        builder.Property(r => r.CreatedAt)
            .IsRequired();

        builder.HasMany<Domain.Entities.RoomMember>("_members")
            .WithOne()
            .HasForeignKey("ChatRoomId_FK")
            .HasPrincipalKey("Id_Guid")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Metadata.FindNavigation("_members")!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(r => r.CreatorId);
        builder.HasIndex(r => r.Type);

        builder.Ignore(r => r.Members);
        builder.Ignore(r => r.DomainEvents);
    }
}
