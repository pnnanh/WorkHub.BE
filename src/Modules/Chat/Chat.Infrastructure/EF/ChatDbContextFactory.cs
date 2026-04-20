using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SharedKernel.Interfaces;

namespace Chat.Infrastructure.EF;

public class ChatDbContextFactory : IDesignTimeDbContextFactory<ChatDbContext>
{
    public ChatDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ChatDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=(localdb)\\mssqllocaldb;Database=WorkHub_Design;Trusted_Connection=True;",
            b => b.MigrationsHistoryTable("__EFMigrationsHistory", "chat"));

        return new ChatDbContext(optionsBuilder.Options, new DesignTimeOrganizationContext());
    }

    private sealed class DesignTimeOrganizationContext : IOrganizationContext
    {
        public Guid? OrganizationId => null;
        public bool HasOrganizationContext => false;
        public void SetOrganizationId(Guid organizationId)
            => throw new NotSupportedException("Design-time organization context cannot be set.");
    }
}
