using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SharedKernel.Interfaces;

namespace Tasks.Infrastructure.EF;

/// <summary>
/// Design-time factory for EF Core migrations
/// </summary>
public class TasksDbContextFactory : IDesignTimeDbContextFactory<TasksDbContext>
{
    public TasksDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<TasksDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=(localdb)\\MSSQLLocalDB;Database=WorkHub;Integrated Security=true;TrustServerCertificate=True;MultipleActiveResultSets=true",
            b => b.MigrationsHistoryTable("__EFMigrationsHistory", "tasks"));

        return new TasksDbContext(optionsBuilder.Options, new DesignTimeOrganizationContext());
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
