using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Calendar.Infrastructure.EF;

namespace Calendar.Infrastructure.EF;

public class CalendarDbContextFactory : IDesignTimeDbContextFactory<CalendarDbContext>
{
    public CalendarDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<CalendarDbContext>();
        optionsBuilder.UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=WorkHub_Design;Trusted_Connection=True;");

        return new CalendarDbContext(optionsBuilder.Options);
    }
}
