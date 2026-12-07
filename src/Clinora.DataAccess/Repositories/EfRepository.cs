using System.Linq.Expressions;
using Clinora.DataAccess.Context;
using Clinora.Entities.Common;
using Microsoft.EntityFrameworkCore;

namespace Clinora.DataAccess.Repositories;

internal class EfRepository<TEntity> : IRepository<TEntity>
    where TEntity : BaseEntity
{
    public EfRepository(ClinicDbContext context) => Context = context;

    protected ClinicDbContext Context { get; }

    protected DbSet<TEntity> Set => Context.Set<TEntity>();

    public Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<IReadOnlyList<TEntity>> ListAsync(
        Expression<Func<TEntity, bool>>? predicate = null, CancellationToken cancellationToken = default)
    {
        var query = Set.AsNoTracking();
        if (predicate is not null)
        {
            query = query.Where(predicate);
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TEntity>> ListWithAsync(
        Expression<Func<TEntity, bool>>? predicate,
        CancellationToken cancellationToken,
        params Expression<Func<TEntity, object?>>[] includes)
    {
        var query = Include(Set.AsNoTracking(), includes);
        if (predicate is not null)
        {
            query = query.Where(predicate);
        }

        return await query.AsSplitQuery().ToListAsync(cancellationToken);
    }

    public Task<TEntity?> FindWithAsync(
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken,
        params Expression<Func<TEntity, object?>>[] includes)
        => Include(Set, includes).AsSplitQuery().FirstOrDefaultAsync(predicate, cancellationToken);

    private static IQueryable<TEntity> Include(
        IQueryable<TEntity> query, Expression<Func<TEntity, object?>>[] includes)
        => includes.Aggregate(query, (current, include) => current.Include(include));

    public Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
        => Set.AnyAsync(predicate, cancellationToken);

    public Task<int> CountAsync(
        Expression<Func<TEntity, bool>>? predicate = null, CancellationToken cancellationToken = default)
        => predicate is null ? Set.CountAsync(cancellationToken) : Set.CountAsync(predicate, cancellationToken);

    public void Add(TEntity entity) => Set.Add(entity);

    public void Remove(TEntity entity) => Set.Remove(entity);

    public void SetExpectedVersion(TEntity entity, uint version)
        => Context.Entry(entity).Property(e => e.Version).OriginalValue = version;
}
