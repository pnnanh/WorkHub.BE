using FileStorage.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FileStorage.Infrastructure.Configurations;

public sealed class FileMetadataConfiguration : IEntityTypeConfiguration<FileMetadata>
{
    public void Configure(EntityTypeBuilder<FileMetadata> builder)
    {
        builder.ToTable("FileMetadata");

        builder.HasKey(f => f.Id);

        builder.Property(f => f.Id)
            .HasConversion(
                id => id.Value,
                value => FileMetadataId.From(value))
            .ValueGeneratedNever();

        builder.Property(f => f.FileName)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(f => f.OriginalFileName)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(f => f.ContentType)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(f => f.Size)
            .IsRequired();

        builder.Property(f => f.StoragePath)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(f => f.UploadedBy)
            .IsRequired();

        builder.Property(f => f.UploadedAt)
            .IsRequired();

        builder.Property(f => f.RelatedEntityType)
            .HasMaxLength(50);

        builder.Property(f => f.RelatedEntityId);

        builder.Property(f => f.AccessControl)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasIndex(f => f.UploadedBy);
        builder.HasIndex(f => f.UploadedAt);
        builder.HasIndex(f => new { f.RelatedEntityType, f.RelatedEntityId });

        builder.Ignore(f => f.DomainEvents);
    }
}
