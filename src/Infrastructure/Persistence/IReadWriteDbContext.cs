using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

/// <summary>
/// Interface for read-only database context operations
/// Used with read replicas for query-heavy operations
/// </summary>
public interface IReadOnlyDbContext
{
    /// <summary>
    /// Get a queryable for the entity type without tracking
    /// </summary>
    IQueryable<T> Query<T>() where T : class;

    /// <summary>
    /// Execute a raw SQL query
    /// </summary>
    IQueryable<T> FromSqlRaw<T>(string sql, params object[] parameters) where T : class;
}

/// <summary>
/// Interface for write database context operations
/// Used with primary database for write operations
/// </summary>
public interface IWriteDbContext
{
    /// <summary>
    /// Get a DbSet for the entity type
    /// </summary>
    DbSet<T> Set<T>() where T : class;

    /// <summary>
    /// Save changes to the database
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Begin a database transaction
    /// </summary>
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Commit the current transaction
    /// </summary>
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Rollback the current transaction
    /// </summary>
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}
