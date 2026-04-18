using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SharedKernel.Interfaces;

namespace Teams.Infrastructure.EF;

/// <summary>
/// Design-time factory for EF Core migrations
/// </summary>
public class TeamsDbContextFactory : IDesignTimeDbContextFactory<TeamsDbContext>
{
    public TeamsDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<TeamsDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=(localdb)\\MSSQLLocalDB;Database=WorkHub;Integrated Security=true;TrustServerCertificate=True;MultipleActiveResultSets=true",
            b => b.MigrationsHistoryTable("__EFMigrationsHistory", "teams"));

        return new TeamsDbContext(optionsBuilder.Options, new DesignTimeOrganizationContext());
    }

    private sealed class DesignTimeOrganizationContext : IOrganizationContext
    {
        public Guid? OrganizationId => null;

        public bool HasOrganizationContext => false;

        public void SetOrganizationId(Guid organizationId)
        {
            throw new NotSupportedException("Design-time organization context cannot be set.");
        }
    }
}
