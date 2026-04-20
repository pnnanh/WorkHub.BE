using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SharedKernel.Interfaces;

namespace Meetings.Infrastructure.EF;

public class MeetingsDbContextFactory : IDesignTimeDbContextFactory<MeetingsDbContext>
{
    public MeetingsDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<MeetingsDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=(localdb)\\MSSQLLocalDB;Database=WorkHub;Integrated Security=true;TrustServerCertificate=True;MultipleActiveResultSets=true",
            b => b.MigrationsHistoryTable("__EFMigrationsHistory", "meetings"));

        return new MeetingsDbContext(optionsBuilder.Options, new DesignTimeOrganizationContext());
    }

    private sealed class DesignTimeOrganizationContext : IOrganizationContext
    {
        public Guid? OrganizationId => null;
        public bool HasOrganizationContext => false;
        public void SetOrganizationId(Guid organizationId)
            => throw new NotSupportedException("Design-time organization context cannot be set.");
    }
}
