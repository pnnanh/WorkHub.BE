using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Persistence;

public abstract class EfRepositoryBase<TEntity, TContext>
    where TEntity : class
    where TContext : DbContext
{
    protected readonly TContext _context;

    protected EfRepositoryBase(TContext context)
    {
        _context = context;
    }

    protected TContext Context => _context;

    protected DbSet<TEntity> Entities => Context.Set<TEntity>();

    protected Task AddEntityAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        return Entities.AddAsync(entity, cancellationToken).AsTask();
    }

    protected Task UpdateEntityAsync(TEntity entity)
    {
        Entities.Update(entity);
        return Task.CompletedTask;
    }
}