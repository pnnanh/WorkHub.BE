using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SharedKernel.Interfaces;

namespace Calendar.Infrastructure.EF;

public class CalendarDbContextFactory : IDesignTimeDbContextFactory<CalendarDbContext>
{
    public CalendarDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<CalendarDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=(localdb)\\mssqllocaldb;Database=WorkHub_Design;Trusted_Connection=True;",
            b => b.MigrationsHistoryTable("__EFMigrationsHistory", "calendar"));

        return new CalendarDbContext(optionsBuilder.Options, new DesignTimeOrganizationContext());
    }

    private sealed class DesignTimeOrganizationContext : IOrganizationContext
    {
        public Guid? OrganizationId => null;
        public bool HasOrganizationContext => false;
        public void SetOrganizationId(Guid organizationId)
            => throw new NotSupportedException("Design-time organization context cannot be set.");
    }
}
