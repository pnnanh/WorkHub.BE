using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Persistence;

public static class OrganizationQueryFilterExtensions
{
    public static ModelBuilder ApplyOrganizationQueryFilters<TContext>(
        this ModelBuilder modelBuilder,
        TContext dbContext)
        where TContext : DbContext
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(IOrganizationScoped).IsAssignableFrom(entityType.ClrType)
                || entityType.ClrType.IsAbstract
                || entityType.FindOwnership() is not null)
            {
                continue;
            }

            var organizationIdProperty = entityType.ClrType.GetProperty(nameof(IOrganizationScoped.OrganizationId));
            if (organizationIdProperty?.PropertyType != typeof(Guid))
            {
                continue;
            }

            var parameter = Expression.Parameter(entityType.ClrType, "entity");
            var entityOrganizationId = Expression.Property(parameter, organizationIdProperty);
            var dbContextExpression = Expression.Constant(dbContext);

            var hasOrganizationContext = Expression.Property(dbContextExpression, "HasOrganizationContext");
            var currentOrganizationId = Expression.Property(dbContextExpression, "CurrentOrganizationId");
            var noContext = Expression.Not(hasOrganizationContext);
            var getValueOrDefault = typeof(Guid?).GetMethod(nameof(Nullable<Guid>.GetValueOrDefault), Type.EmptyTypes)!;
            var currentOrganizationIdValue = Expression.Call(currentOrganizationId, getValueOrDefault);
            var organizationMatch = Expression.Equal(entityOrganizationId, currentOrganizationIdValue);
            Expression body = Expression.OrElse(noContext, organizationMatch);

            if (typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType))
            {
                var isDeletedProperty = entityType.ClrType.GetProperty(nameof(ISoftDeletable.IsDeleted));
                if (isDeletedProperty?.PropertyType == typeof(bool))
                {
                    var isDeletedExpression = Expression.Property(parameter, isDeletedProperty);
                    var notDeletedExpression = Expression.Not(isDeletedExpression);
                    body = Expression.AndAlso(body, notDeletedExpression);
                }
            }

            entityType.SetQueryFilter(Expression.Lambda(body, parameter));
        }

        return modelBuilder;
    }
}
