using BuildingBlocks.Domain;
using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Persistence;

public static class ModelBuilderExtensions
{
    /// <summary>
    /// Configures a SQL Server <c>rowversion</c> concurrency token on every registered
    /// aggregate root entity type (i.e. types implementing <see cref="IAggregateRoot"/>).
    ///
    /// Call this AFTER <c>ApplyConfigurationsFromAssembly()</c> so all entity types are
    /// already registered in the model before this scan runs.
    /// </summary>
    public static ModelBuilder ApplyRowVersionToAggregateRoots(this ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
            .Where(et =>
                typeof(IAggregateRoot).IsAssignableFrom(et.ClrType) &&
                !et.ClrType.IsAbstract &&
                et.FindOwnership() == null))   // skip owned entity types
        {
            modelBuilder.Entity(entityType.ClrType)
                .Property<byte[]>("RowVersion")
                .IsRowVersion();
        }

        return modelBuilder;
    }
}
