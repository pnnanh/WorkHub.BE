using AuditLog.Application;
using AuditLog.Domain.Aggregates;
using BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Interfaces;

namespace AuditLog.Infrastructure.EF;

public sealed class AuditLogDbContext : DbContext, IAuditLogUnitOfWork
{
    public DbSet<AuditLogEntry> AuditLogs => Set<AuditLogEntry>();

    public AuditLogDbContext(DbContextOptions<AuditLogDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("auditlog");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AuditLogDbContext).Assembly);
        modelBuilder.ApplyRowVersionToAggregateRoots();
        base.OnModelCreating(modelBuilder);
    }
}
