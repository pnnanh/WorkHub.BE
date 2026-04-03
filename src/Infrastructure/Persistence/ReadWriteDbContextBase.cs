using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using BuildingBlocks.Results;

namespace Infrastructure.Persistence;

/// <summary>
/// Base class for read-only DbContext connected to a read replica
/// Optimized for query performance with no tracking by default
/// </summary>
public abstract class ReadOnlyDbContextBase : DbContext, IReadOnlyDbContext
{
    protected ReadOnlyDbContextBase(DbContextOptions options) : base(options)
    {
        // Disable change tracking for better read performance
        ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
        ChangeTracker.AutoDetectChangesEnabled = false;
    }

    public virtual IQueryable<T> Query<T>() where T : class
    {
        return Set<T>().AsNoTracking();
    }

    public virtual IQueryable<T> FromSqlRaw<T>(string sql, params object[] parameters) where T : class
    {
        return Set<T>().FromSqlRaw(sql, parameters).AsNoTracking();
    }

    /// <summary>
    /// Prevent saves on read-only context
    /// </summary>
    public override int SaveChanges()
    {
        throw new InvalidOperationException(ErrorCodes.PersistenceReadOnlyContextWriteAttempt);
    }

    /// <summary>
    /// Prevent saves on read-only context
    /// </summary>
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        throw new InvalidOperationException(ErrorCodes.PersistenceReadOnlyContextWriteAttempt);
    }
}

/// <summary>
/// Base class for write DbContext connected to the primary database
/// Supports full CRUD operations and transactions
/// </summary>
public abstract class WriteDbContextBase : DbContext, IWriteDbContext
{
    private IDbContextTransaction? _currentTransaction;

    protected WriteDbContextBase(DbContextOptions options) : base(options)
    {
    }

    public virtual async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_currentTransaction != null)
        {
            throw new InvalidOperationException(ErrorCodes.PersistenceTransactionAlreadyInProgress);
        }

        _currentTransaction = await Database.BeginTransactionAsync(cancellationToken);
    }

    public virtual async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_currentTransaction == null)
        {
            throw new InvalidOperationException(ErrorCodes.PersistenceTransactionNotStarted);
        }

        try
        {
            await SaveChangesAsync(cancellationToken);
            await _currentTransaction.CommitAsync(cancellationToken);
        }
        finally
        {
            await _currentTransaction.DisposeAsync();
            _currentTransaction = null;
        }
    }

    public virtual async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_currentTransaction == null)
        {
            return;
        }

        try
        {
            await _currentTransaction.RollbackAsync(cancellationToken);
        }
        finally
        {
            await _currentTransaction.DisposeAsync();
            _currentTransaction = null;
        }
    }

    public override void Dispose()
    {
        _currentTransaction?.Dispose();
        base.Dispose();
    }

    public override async ValueTask DisposeAsync()
    {
        if (_currentTransaction != null)
        {
            await _currentTransaction.DisposeAsync();
        }
        await base.DisposeAsync();
    }
}
