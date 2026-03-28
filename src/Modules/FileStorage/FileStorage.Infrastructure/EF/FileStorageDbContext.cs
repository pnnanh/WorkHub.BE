using BuildingBlocks.Persistence;
using FileStorage.Application;
using FileStorage.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Interfaces;

namespace FileStorage.Infrastructure.EF;

public sealed class FileStorageDbContext : DbContext, IFileStorageUnitOfWork
{
    public DbSet<FileMetadata> FileMetadata => Set<FileMetadata>();

    public FileStorageDbContext(DbContextOptions<FileStorageDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("filestorage");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FileStorageDbContext).Assembly);
        modelBuilder.ApplyRowVersionToAggregateRoots();
        base.OnModelCreating(modelBuilder);
    }
}
