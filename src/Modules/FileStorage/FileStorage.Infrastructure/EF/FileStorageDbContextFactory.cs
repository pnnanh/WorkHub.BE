using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using FileStorage.Infrastructure.EF;

namespace FileStorage.Infrastructure.EF;

public class FileStorageDbContextFactory : IDesignTimeDbContextFactory<FileStorageDbContext>
{
    public FileStorageDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<FileStorageDbContext>();
        optionsBuilder.UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=WorkHub_Design;Trusted_Connection=True;");

        return new FileStorageDbContext(optionsBuilder.Options);
    }
}
